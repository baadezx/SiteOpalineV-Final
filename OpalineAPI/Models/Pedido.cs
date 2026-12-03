using System.ComponentModel.DataAnnotations;

namespace OpalineAPI.Models;

public enum StatusPedido
{
    Pendente = 0,   // criado; aguardando separação/pagamento
    Enviado = 1,
    Entregue = 2,
    Cancelado = 3
}

/// <summary>Endereço copiado para o pedido (histórico imutável, mesmo se o usuário editar/remover o endereço depois).</summary>
public class EnderecoEntrega
{
    public string Cep { get; set; } = string.Empty;
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string? Complemento { get; set; }
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class Pedido
{
    public Guid Id { get; set; }

    [Required]
    public string UsuarioId { get; set; } = string.Empty;
    public Usuario? Usuario { get; set; }

    public DateTime DataCriacao { get; set; }
    public StatusPedido Status { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Frete { get; set; }
    public decimal ValorTotal { get; set; }

    [StringLength(50)]
    public string MetodoPagamento { get; set; } = string.Empty;

    [StringLength(30)]
    public string FreteCodigo { get; set; } = string.Empty;
    [StringLength(80)]
    public string FreteNome { get; set; } = string.Empty;
    public int FretePrazoDias { get; set; }

    public DateTime DataEntregaPrevista { get; set; }
    public DateTime? DataEntregue { get; set; }
    public DateTime? DataCancelamento { get; set; }

    public EnderecoEntrega EnderecoEntrega { get; set; } = new();

    public List<ItemPedido> Itens { get; set; } = new();
}

public class ItemPedido
{
    public Guid Id { get; set; }
    public Guid PedidoId { get; set; }
    public Pedido? Pedido { get; set; }

    public Guid ProdutoId { get; set; }
    public Produto? Produto { get; set; }

    /// <summary>Nome do produto no momento da compra (histórico).</summary>
    [StringLength(50)]
    public string NomeProduto { get; set; } = string.Empty;

    public int Quantidade { get; set; }

    /// <summary>Preço unitário cobrado no momento da compra (já considera promoção). Nunca muda depois.</summary>
    public decimal PrecoUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
