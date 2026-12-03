using System.ComponentModel.DataAnnotations;
using OpalineAPI.Models;

namespace OpalineAPI.Dtos;

// ---- Autenticação ----------------------------------------------------------
public class RegisterRequest
{
    [Required(ErrorMessage = "Informe seu nome."), StringLength(80)]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe seu e-mail."), EmailAddress(ErrorMessage = "E-mail inválido."), StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Crie uma senha."), StringLength(100)]
    public string Senha { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Senha { get; set; } = string.Empty;
}

public class RefreshRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; set; } = string.Empty;
}

public record UsuarioResponse(string Id, string Email, string? Nome, IList<string> Roles);

public record AuthResponse(string AccessToken, DateTime AccessTokenExpiraEm, string RefreshToken, DateTime RefreshTokenExpiraEm, UsuarioResponse Usuario);

// ---- Endereços --------------------------------------------------------------
public class EnderecoRequest
{
    [Required(ErrorMessage = "Dê um nome ao endereço (ex.: Casa)."), StringLength(40)]
    public string Identificacao { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o CEP."), RegularExpression(@"^\d{5}-?\d{3}$", ErrorMessage = "CEP inválido.")]
    public string Cep { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o logradouro."), StringLength(150)]
    public string Logradouro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o número."), StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Complemento { get; set; }

    [Required(ErrorMessage = "Informe o bairro."), StringLength(80)]
    public string Bairro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a cidade."), StringLength(80)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o estado."), RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "Use a sigla do estado (ex.: SP).")]
    public string Estado { get; set; } = string.Empty;
}

public record EnderecoResponse(Guid Id, string Identificacao, string Cep, string Logradouro, string Numero, string? Complemento, string Bairro, string Cidade, string Estado)
{
    public static EnderecoResponse De(Endereco e) => new(e.Id, e.Identificacao, e.Cep, e.Logradouro, e.Numero, e.Complemento, e.Bairro, e.Cidade, e.Estado);
}

// ---- Frete -----------------------------------------------------------------
public record FreteOpcaoResponse(string Codigo, string Nome, decimal Valor, int PrazoDias);

public record FreteOpcaoAdminResponse(Guid Id, string Codigo, string Nome, decimal Valor, int PrazoDias, bool Ativo)
{
    public static FreteOpcaoAdminResponse De(FreteOpcao f) => new(f.Id, f.Codigo, f.Nome, f.Valor, f.PrazoDias, f.Ativo);
}

public class FreteOpcaoRequest
{
    [Required(ErrorMessage = "Informe o código."), StringLength(30), RegularExpression(@"^[a-z0-9\-_]+$", ErrorMessage = "Use só letras minúsculas, números, - e _.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome."), StringLength(80)]
    public string Nome { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "O valor não pode ser negativo.")]
    public decimal Valor { get; set; }

    [Range(1, 365, ErrorMessage = "O prazo deve ser de 1 a 365 dias.")]
    public int PrazoDias { get; set; }

    public bool Ativo { get; set; } = true;
}

// ---- Pedidos ----------------------------------------------------------------
public class ItemPedidoRequest
{
    public Guid ProdutoId { get; set; }
    public int Quantidade { get; set; }
}

public class CriarPedidoRequest
{
    [Required, MinLength(1, ErrorMessage = "O pedido precisa de ao menos um item.")]
    public List<ItemPedidoRequest> Itens { get; set; } = new();

    [Required]
    public Guid EnderecoId { get; set; }

    [Required, StringLength(30)]
    public string FreteCodigo { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string MetodoPagamento { get; set; } = string.Empty;
}

public class AtualizarStatusRequest
{
    [Required]
    public StatusPedido Status { get; set; }
}

public record ItemPedidoResponse(Guid ProdutoId, string NomeProduto, int Quantidade, decimal PrecoUnitario, decimal Subtotal);

public record PedidoResponse(
    Guid Id, string Status, DateTime DataCriacao, decimal Subtotal, decimal Desconto, decimal Frete, decimal ValorTotal,
    string MetodoPagamento, string FreteNome, int FretePrazoDias, DateTime DataEntregaPrevista, DateTime? DataEntregue, DateTime? DataCancelamento,
    EnderecoEntrega Endereco, List<ItemPedidoResponse> Itens)
{
    public static PedidoResponse De(Pedido p) => new(
        p.Id, p.Status.ToString(), p.DataCriacao, p.Subtotal, p.Desconto, p.Frete, p.ValorTotal,
        p.MetodoPagamento, p.FreteNome, p.FretePrazoDias, p.DataEntregaPrevista, p.DataEntregue, p.DataCancelamento,
        p.EnderecoEntrega,
        p.Itens.Select(i => new ItemPedidoResponse(i.ProdutoId, i.NomeProduto, i.Quantidade, i.PrecoUnitario, i.Subtotal)).ToList());
}
