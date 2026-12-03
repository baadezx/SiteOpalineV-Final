using System.ComponentModel.DataAnnotations;

namespace Opaline_PF.Models.Api;

// Contratos da OpalineAPI (fase 2).

public class CategoriaDto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
}

public class ProdutoDto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public decimal? PrecoPromocional { get; set; }
    public string? ImagemUrl { get; set; }
    public DateTime DataCriacao { get; set; }
    public int? Estoque { get; set; }
    public Guid CategoriaId { get; set; }
    public CategoriaDto? Categoria { get; set; }

    public bool TemPromocao => PrecoPromocional.HasValue && PrecoPromocional.Value > 0 && PrecoPromocional.Value < Preco;
    public decimal PrecoFinal => TemPromocao ? PrecoPromocional!.Value : Preco;
    public int PercentualDesconto => TemPromocao ? (int)Math.Round((1 - PrecoPromocional!.Value / Preco) * 100) : 0;

    // Estoque nulo = não controlado (sem limite).
    public bool Disponivel => !Estoque.HasValue || Estoque.Value > 0;
    public int QuantidadeMaxima => Estoque.HasValue ? Math.Max(Estoque.Value, 0) : 99;
    public bool EstoqueBaixo => Estoque.HasValue && Estoque.Value > 0 && Estoque.Value <= 5;
}

// ---- Autenticação ----
public class UsuarioDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Nome { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiraEm { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiraEm { get; set; }
    public UsuarioDto Usuario { get; set; } = new();
}

// ---- Endereços ----
public class EnderecoDto
{
    public Guid Id { get; set; }
    public string Identificacao { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string? Complemento { get; set; }
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;

    public string CepFormatado => Cep.Length == 8 ? $"{Cep[..5]}-{Cep[5..]}" : Cep;
    public string Linha1 => $"{Logradouro}, {Numero}" + (string.IsNullOrWhiteSpace(Complemento) ? "" : $" - {Complemento}");
    public string Linha2 => $"{Bairro} · {Cidade}/{Estado} · CEP {CepFormatado}";
}

public class EnderecoForm
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Dê um nome ao endereço (ex.: Casa)."), StringLength(40, ErrorMessage = "Máximo de 40 caracteres.")]
    [Display(Name = "Identificação")]
    public string Identificacao { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o CEP."), RegularExpression(@"^\d{5}-?\d{3}$", ErrorMessage = "CEP inválido (use 00000-000).")]
    public string Cep { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o logradouro."), StringLength(150)]
    public string Logradouro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o número."), StringLength(20)]
    [Display(Name = "Número")]
    public string Numero { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Complemento { get; set; }

    [Required(ErrorMessage = "Informe o bairro."), StringLength(80)]
    public string Bairro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a cidade."), StringLength(80)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o estado."), RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "Use a sigla do estado (ex.: SP).")]
    public string Estado { get; set; } = string.Empty;

    public static EnderecoForm De(EnderecoDto e) => new()
    {
        Id = e.Id, Identificacao = e.Identificacao, Cep = e.CepFormatado, Logradouro = e.Logradouro, Numero = e.Numero,
        Complemento = e.Complemento, Bairro = e.Bairro, Cidade = e.Cidade, Estado = e.Estado
    };
}

// ---- Frete ----
public class FreteOpcaoDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int PrazoDias { get; set; }
}

// ---- Pedidos ----
public class ItemPedidoRequest
{
    public Guid ProdutoId { get; set; }
    public int Quantidade { get; set; }
}

public class CriarPedidoRequest
{
    public List<ItemPedidoRequest> Itens { get; set; } = new();
    public Guid EnderecoId { get; set; }
    public string FreteCodigo { get; set; } = string.Empty;
    public string MetodoPagamento { get; set; } = string.Empty;
}

public class EnderecoEntregaDto
{
    public string Cep { get; set; } = string.Empty;
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string? Complemento { get; set; }
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;

    public string Linha1 => $"{Logradouro}, {Numero}" + (string.IsNullOrWhiteSpace(Complemento) ? "" : $" - {Complemento}");
    public string Linha2 => $"{Bairro} · {Cidade}/{Estado} · CEP {(Cep.Length == 8 ? Cep[..5] + "-" + Cep[5..] : Cep)}";
}

public class ItemPedidoDto
{
    public Guid ProdutoId { get; set; }
    public string NomeProduto { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal Subtotal { get; set; }
}

public class PedidoDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Frete { get; set; }
    public decimal ValorTotal { get; set; }
    public string MetodoPagamento { get; set; } = string.Empty;
    public string FreteNome { get; set; } = string.Empty;
    public int FretePrazoDias { get; set; }
    public DateTime DataEntregaPrevista { get; set; }
    public DateTime? DataEntregue { get; set; }
    public DateTime? DataCancelamento { get; set; }
    public EnderecoEntregaDto Endereco { get; set; } = new();
    public List<ItemPedidoDto> Itens { get; set; } = new();

    public bool PodeCancelar => Status == "Pendente";
    public string StatusTexto => Status switch
    {
        "Pendente" => "Aguardando envio",
        "Enviado" => "Enviado",
        "Entregue" => "Entregue",
        "Cancelado" => "Cancelado",
        _ => Status
    };
    public string StatusCss => Status switch
    {
        "Entregue" => "op-status--ok",
        "Cancelado" => "op-status--off",
        _ => "op-status--wait"
    };
}

// ---- Administração ----
public class ProdutoForm : IValidatableObject
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe o nome."), StringLength(50, ErrorMessage = "Máximo de 50 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição."), StringLength(100, ErrorMessage = "Máximo de 100 caracteres.")]
    public string Descricao { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal Preco { get; set; }

    [Display(Name = "Preço promocional")]
    public decimal? PrecoPromocional { get; set; }

    [Display(Name = "URL da imagem"), StringLength(500)]
    public string? ImagemUrl { get; set; }

    [Range(0, 1000000, ErrorMessage = "O estoque não pode ser negativo.")]
    public int? Estoque { get; set; }

    [Required(ErrorMessage = "Escolha a categoria.")]
    public Guid? CategoriaId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (PrecoPromocional.HasValue && (PrecoPromocional.Value <= 0 || PrecoPromocional.Value >= Preco))
            yield return new ValidationResult("O preço promocional deve ser maior que zero e menor que o preço original.", new[] { nameof(PrecoPromocional) });
        if (!string.IsNullOrWhiteSpace(ImagemUrl))
        {
            var url = ImagemUrl.Trim();
            var ok = (url.StartsWith('/') && !url.StartsWith("//")) || (Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps));
            if (!ok) yield return new ValidationResult("Use uma URL http(s) ou um caminho iniciado por '/'.", new[] { nameof(ImagemUrl) });
        }
    }

    public static ProdutoForm De(ProdutoDto p) => new()
    {
        Id = p.Id, Nome = p.Nome, Descricao = p.Descricao, Preco = p.Preco, PrecoPromocional = p.PrecoPromocional,
        ImagemUrl = p.ImagemUrl, Estoque = p.Estoque, CategoriaId = p.CategoriaId
    };
}

public class CategoriaForm
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe o nome."), StringLength(50, ErrorMessage = "Máximo de 50 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a descrição."), StringLength(100, ErrorMessage = "Máximo de 100 caracteres.")]
    public string Descricao { get; set; } = string.Empty;
}

public class FreteAdminDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int PrazoDias { get; set; }
    public bool Ativo { get; set; }
}

public class FreteForm
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe o código."), StringLength(30), RegularExpression(@"^[a-z0-9\-_]+$", ErrorMessage = "Use só letras minúsculas, números, - e _.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome."), StringLength(80)]
    public string Nome { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "O valor não pode ser negativo.")]
    public decimal Valor { get; set; }

    [Range(1, 365, ErrorMessage = "O prazo deve ser de 1 a 365 dias.")]
    [Display(Name = "Prazo (dias)")]
    public int PrazoDias { get; set; } = 5;

    public bool Ativo { get; set; } = true;

    public static FreteForm De(FreteAdminDto f) => new() { Id = f.Id, Codigo = f.Codigo, Nome = f.Nome, Valor = f.Valor, PrazoDias = f.PrazoDias, Ativo = f.Ativo };
}
