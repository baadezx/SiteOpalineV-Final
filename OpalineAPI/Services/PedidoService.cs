using Microsoft.EntityFrameworkCore;
using OpalineAPI.Data;
using OpalineAPI.Dtos;
using OpalineAPI.Models;

namespace OpalineAPI.Services;

public record PedidoResultado(Pedido? Pedido, string? Erro, int Status = 400)
{
    public bool Ok => Pedido != null;
}

public class PedidoService
{
    public static readonly string[] MetodosPagamento = { "Pix", "Cartão de crédito", "Cartão de débito" };
    private const int MaxItens = 50;
    private const int MaxPorItem = 99;

    private readonly AppDbContext _db;
    private readonly FreteService _frete;

    public PedidoService(AppDbContext db, FreteService frete)
    {
        _db = db;
        _frete = frete;
    }

    /// <summary>
    /// Cria o pedido inteiro em UMA transação: valida produtos/estoque/preços no banco (nunca confia no client),
    /// baixa o estoque de forma atômica e grava pedido + itens. Qualquer falha desfaz tudo.
    /// </summary>
    public async Task<PedidoResultado> CriarAsync(string userId, CriarPedidoRequest req, CancellationToken ct = default)
    {
        if (req.Itens == null || req.Itens.Count == 0) return new(null, "O pedido precisa de ao menos um item.");
        if (!MetodosPagamento.Contains(req.MetodoPagamento)) return new(null, "Forma de pagamento inválida.");

        var frete = await _frete.ObterAtivoAsync(req.FreteCodigo, ct);
        if (frete == null) return new(null, "Opção de entrega indisponível.");

        // Une itens repetidos do mesmo produto.
        var itens = req.Itens.GroupBy(i => i.ProdutoId).Select(g => new ItemPedidoRequest { ProdutoId = g.Key, Quantidade = g.Sum(x => x.Quantidade) }).ToList();
        if (itens.Count > MaxItens) return new(null, $"O pedido aceita no máximo {MaxItens} produtos diferentes.");
        if (itens.Any(i => i.Quantidade <= 0 || i.Quantidade > MaxPorItem)) return new(null, $"A quantidade de cada item deve estar entre 1 e {MaxPorItem}.");

        var endereco = await _db.Enderecos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == req.EnderecoId && e.UsuarioId == userId, ct);
        if (endereco == null) return new(null, "Endereço de entrega inválido.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var ids = itens.Select(i => i.ProdutoId).ToList();
            var produtos = await _db.Produtos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

            var agora = DateTime.UtcNow;
            var pedido = new Pedido
            {
                UsuarioId = userId,
                DataCriacao = agora,
                Status = StatusPedido.Pendente,
                MetodoPagamento = req.MetodoPagamento,
                FreteCodigo = frete.Codigo,
                FreteNome = frete.Nome,
                FretePrazoDias = frete.PrazoDias,
                Frete = frete.Valor,
                Desconto = 0m, // sem cupons/descontos configurados
                DataEntregaPrevista = agora.AddDays(frete.PrazoDias).Date,
                EnderecoEntrega = new EnderecoEntrega
                {
                    Cep = endereco.Cep, Logradouro = endereco.Logradouro, Numero = endereco.Numero,
                    Complemento = endereco.Complemento, Bairro = endereco.Bairro, Cidade = endereco.Cidade, Estado = endereco.Estado
                }
            };

            foreach (var item in itens)
            {
                if (!produtos.TryGetValue(item.ProdutoId, out var produto))
                {
                    await tx.RollbackAsync(ct);
                    return new(null, "Um dos produtos do pedido não existe mais.", 409);
                }

                // Baixa de estoque atômica: só atualiza se ainda houver saldo (evita vender além do estoque em compras simultâneas).
                if (produto.Estoque.HasValue)
                {
                    var qtd = item.Quantidade;
                    var afetadas = await _db.Produtos
                        .Where(p => p.Id == produto.Id && p.Estoque >= qtd)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estoque, p => p.Estoque - qtd), ct);
                    if (afetadas == 0)
                    {
                        await tx.RollbackAsync(ct);
                        return new(null, $"Estoque insuficiente para \"{produto.Nome}\".", 409);
                    }
                }

                var preco = produto.PrecoAtual; // preço lido do banco, já considerando promoção válida
                pedido.Itens.Add(new ItemPedido
                {
                    ProdutoId = produto.Id,
                    NomeProduto = produto.Nome,
                    Quantidade = item.Quantidade,
                    PrecoUnitario = preco,
                    Subtotal = preco * item.Quantidade
                });
            }

            pedido.Subtotal = pedido.Itens.Sum(i => i.Subtotal);
            pedido.ValorTotal = pedido.Subtotal - pedido.Desconto + pedido.Frete;

            _db.Pedidos.Add(pedido);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(pedido, null, 201);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>Uso administrativo: todos os pedidos, mais recentes primeiro.</summary>
    public Task<List<Pedido>> ListarTodosAsync(CancellationToken ct = default)
        => _db.Pedidos.AsNoTracking().Include(p => p.Itens).OrderByDescending(p => p.DataCriacao).Take(500).ToListAsync(ct);

    public Task<List<Pedido>> ListarDoUsuarioAsync(string userId, CancellationToken ct = default)
        => _db.Pedidos.AsNoTracking().Include(p => p.Itens).Where(p => p.UsuarioId == userId).OrderByDescending(p => p.DataCriacao).ToListAsync(ct);

    public Task<Pedido?> ObterDoUsuarioAsync(string userId, Guid id, CancellationToken ct = default)
        => _db.Pedidos.AsNoTracking().Include(p => p.Itens).FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == userId, ct);

    /// <summary>Cancela um pedido do próprio usuário (só enquanto Pendente) e devolve o estoque, tudo em transação.</summary>
    public async Task<PedidoResultado> CancelarAsync(string userId, Guid id, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var pedido = await _db.Pedidos.Include(p => p.Itens).FirstOrDefaultAsync(p => p.Id == id && p.UsuarioId == userId, ct);
        if (pedido == null) return new(null, "Pedido não encontrado.", 404);
        if (pedido.Status != StatusPedido.Pendente) return new(null, "Só é possível cancelar pedidos que ainda não foram enviados.", 409);

        foreach (var item in pedido.Itens)
        {
            var qtd = item.Quantidade;
            await _db.Produtos
                .Where(p => p.Id == item.ProdutoId && p.Estoque != null)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estoque, p => p.Estoque + qtd), ct);
        }

        pedido.Status = StatusPedido.Cancelado;
        pedido.DataCancelamento = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(pedido, null, 200);
    }

    /// <summary>Uso administrativo: Pendente → Enviado → Entregue. Cancelamento só pelo endpoint de cancelar.</summary>
    public async Task<PedidoResultado> AtualizarStatusAsync(Guid id, StatusPedido novo, CancellationToken ct = default)
    {
        var pedido = await _db.Pedidos.Include(p => p.Itens).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pedido == null) return new(null, "Pedido não encontrado.", 404);

        var valido = (pedido.Status, novo) switch
        {
            (StatusPedido.Pendente, StatusPedido.Enviado) => true,
            (StatusPedido.Enviado, StatusPedido.Entregue) => true,
            _ => false
        };
        if (!valido) return new(null, $"Transição inválida: {pedido.Status} → {novo}.", 409);

        pedido.Status = novo;
        if (novo == StatusPedido.Entregue) pedido.DataEntregue = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new(pedido, null, 200);
    }
}
