using Microsoft.EntityFrameworkCore;
using OpalineAPI.Data;
using OpalineAPI.Models;

namespace OpalineAPI.Repositories
{
    // Repositório responsável por operações de persistência relacionadas a Livro (Produto)
    public class ProdutoRepository
    {
        private readonly AppDbContext _context;

        public ProdutoRepository(AppDbContext context)
        {
            _context = context;
        }

        // Retorna todos os livros
        public async Task<List<Produto>> GetAll()
        {
            return await _context.Produtos
                .Include(p => p.Categoria) // Inclui a categoria relacionada
                .ToListAsync(); // Lista todos os produtos encontrados
        }

        // Busca um produto pelo Id
        public async Task<Produto?> GetById(Guid id)
        {
            return await _context.Produtos
                .Include(p => p.Categoria) // Inclui a categoria relacionada ao produto
                .FirstOrDefaultAsync(p => p.Id == id); // Puxa o produto com o Id em questão
        }

        /// <summary>Produtos mais recentes pela DataCriacao (novidades).</summary>
        public async Task<List<Produto>> GetNovidades(int quantidade)
        {
            return await _context.Produtos
                .Include(p => p.Categoria)
                .OrderByDescending(p => p.DataCriacao)
                .Take(quantidade)
                .ToListAsync();
        }

        /// <summary>Mais vendidos: soma das quantidades em pedidos não cancelados. Só retorna produtos com vendas reais.</summary>
        public async Task<List<Produto>> GetMaisVendidos(int quantidade)
        {
            var ranking = await _context.ItensPedido
                .Where(i => i.Pedido!.Status != StatusPedido.Cancelado)
                .GroupBy(i => i.ProdutoId)
                .Select(g => new { ProdutoId = g.Key, Total = g.Sum(x => x.Quantidade) })
                .OrderByDescending(x => x.Total)
                .Take(quantidade)
                .ToListAsync();

            var ids = ranking.Select(r => r.ProdutoId).ToList();
            var produtos = await _context.Produtos.Include(p => p.Categoria).Where(p => ids.Contains(p.Id)).ToListAsync();
            return ids.Select(id => produtos.First(p => p.Id == id)).ToList();
        }

        public Task<bool> CategoriaExiste(Guid categoriaId) => _context.Categorias.AnyAsync(c => c.Id == categoriaId);

        public Task<bool> TemPedidos(Guid produtoId) => _context.ItensPedido.AnyAsync(i => i.ProdutoId == produtoId);

        /// <summary>Cria um novo produto; Id e DataCriacao são definidos pelo servidor.</summary>
        public async Task<Produto> Post(Produto produto)
        {
            produto.Id = Guid.NewGuid();
            produto.DataCriacao = DateTime.UtcNow;
            produto.Categoria = null;
            _context.Produtos.Add(produto);
            await _context.SaveChangesAsync();
            return produto;
        }

        /// <summary>Atualiza os campos editáveis preservando a DataCriacao original. False se não existir.</summary>
        public async Task<bool> PutP(Produto produto)
        {
            var atual = await _context.Produtos.FirstOrDefaultAsync(p => p.Id == produto.Id);
            if (atual == null) return false;

            atual.Nome = produto.Nome;
            atual.Descricao = produto.Descricao;
            atual.Preco = produto.Preco;
            atual.PrecoPromocional = produto.PrecoPromocional;
            atual.ImagemUrl = string.IsNullOrWhiteSpace(produto.ImagemUrl) ? null : produto.ImagemUrl.Trim();
            atual.Estoque = produto.Estoque;
            atual.CategoriaId = produto.CategoriaId;
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>Remove o produto. False se não existir.</summary>
        public async Task<bool> Delete(Guid id)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null) return false;

            _context.Produtos.Remove(produto);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
