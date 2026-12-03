using Opaline_PF.Models.Api;

namespace Opaline_PF.Models;

public class HomeViewModel
{
    public List<ProdutoDto> Novidades { get; set; } = new();
    public List<ProdutoDto> Vitrine { get; set; } = new();
    public List<ProdutoDto> MaisVendidos { get; set; } = new();
    public List<CategoriaDto> Categorias { get; set; } = new();
    public string? ErroApi { get; set; }
}

public class CatalogoViewModel
{
    public List<ProdutoDto> Produtos { get; set; } = new();
    public List<CategoriaDto> Categorias { get; set; } = new();
    public string? Q { get; set; }
    public Guid? CategoriaId { get; set; }
    public string Ordem { get; set; } = "nome";
    public int Pagina { get; set; } = 1;
    public int TotalPaginas { get; set; } = 1;
    public int Total { get; set; }
    public string? ErroApi { get; set; }
    public string? NomeCategoria => CategoriaId.HasValue ? Categorias.FirstOrDefault(c => c.Id == CategoriaId.Value)?.Nome : null;
}

public class ProdutoDetalheViewModel
{
    public ProdutoDto Produto { get; set; } = new();
    public List<ProdutoDto> Relacionados { get; set; } = new();
    public int QuantidadeNaSacola { get; set; }
}

public class CarrinhoItemViewModel
{
    public ProdutoDto Produto { get; set; } = new();
    public int Quantidade { get; set; }
    public string? Aviso { get; set; }
    public bool Valido => Aviso == null;
    public decimal Subtotal => Produto.PrecoFinal * Quantidade;
}

public class CarrinhoViewModel
{
    public List<CarrinhoItemViewModel> Itens { get; set; } = new();
    public string? ErroApi { get; set; }
    public int Removidos { get; set; }
    public int TotalUnidades => Itens.Sum(i => i.Quantidade);
    public decimal Total => Itens.Sum(i => i.Subtotal);
    public bool PodeFinalizar => Itens.Count > 0 && Itens.All(i => i.Valido);
}

public class CheckoutViewModel
{
    public static readonly string[] Metodos = { "Pix", "Cartão de crédito", "Cartão de débito" };

    public CarrinhoViewModel Carrinho { get; set; } = new();
    public string Email { get; set; } = string.Empty;
    public List<EnderecoDto> Enderecos { get; set; } = new();
    public List<FreteOpcaoDto> FreteOpcoes { get; set; } = new();
    public Guid? EnderecoId { get; set; }
    public string? FreteCodigo { get; set; }
    public string? MetodoPagamento { get; set; }
    public string? Erro { get; set; }

    public FreteOpcaoDto? FreteSelecionado => FreteOpcoes.FirstOrDefault(f => f.Codigo == FreteCodigo);
    public decimal TotalComFrete => Carrinho.Total + (FreteSelecionado?.Valor ?? 0m);
}

public class ContaViewModel
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int TotalPedidos { get; set; }
    public int TotalEnderecos { get; set; }
}

public class EnderecosViewModel
{
    public List<EnderecoDto> Enderecos { get; set; } = new();
}

public class LoginViewModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Informe seu e-mail.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "E-mail inválido.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Informe sua senha.")]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Informe seu nome.")]
    [System.ComponentModel.DataAnnotations.StringLength(80)]
    public string Nome { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Informe seu e-mail.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "E-mail inválido.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Crie uma senha.")]
    [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter pelo menos 8 caracteres.")]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Confirme a senha.")]
    [System.ComponentModel.DataAnnotations.Compare(nameof(Senha), ErrorMessage = "As senhas não coincidem.")]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    [System.ComponentModel.DataAnnotations.Display(Name = "Confirmar senha")]
    public string ConfirmarSenha { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
