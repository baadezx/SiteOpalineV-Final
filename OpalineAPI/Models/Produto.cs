using System.ComponentModel.DataAnnotations;

namespace OpalineAPI.Models;

public class Produto : IValidatableObject
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Descricao { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Currency)]
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal Preco { get; set; }

    /// <summary>Preço promocional. Nulo = sem promoção. Quando informado, deve ser menor que o Preco.</summary>
    [DataType(DataType.Currency)]
    public decimal? PrecoPromocional { get; set; }

    /// <summary>URL da imagem (http/https ou caminho relativo iniciado por "/").</summary>
    [StringLength(500)]
    public string? ImagemUrl { get; set; }

    /// <summary>Data de cadastro (UTC). Usada para "novidades/lançamentos".</summary>
    public DateTime DataCriacao { get; set; }

    /// <summary>Estoque. Nulo = não controlado (sem limite).</summary>
    public int? Estoque { get; set; }

    public Guid CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    /// <summary>Promoção válida: existe e é estritamente menor que o preço original.</summary>
    public bool TemPromocao => PrecoPromocional.HasValue && PrecoPromocional.Value > 0 && PrecoPromocional.Value < Preco;

    /// <summary>Preço efetivamente cobrado hoje.</summary>
    public decimal PrecoAtual => TemPromocao ? PrecoPromocional!.Value : Preco;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PrecoPromocional.HasValue && (PrecoPromocional.Value <= 0 || PrecoPromocional.Value >= Preco))
            yield return new ValidationResult("O preço promocional deve ser maior que zero e menor que o preço original.", new[] { nameof(PrecoPromocional) });

        if (Estoque.HasValue && Estoque.Value < 0)
            yield return new ValidationResult("O estoque não pode ser negativo.", new[] { nameof(Estoque) });

        if (!string.IsNullOrWhiteSpace(ImagemUrl))
        {
            var url = ImagemUrl.Trim();
            var ok = (url.StartsWith('/') && !url.StartsWith("//")) ||
                     (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
            if (!ok)
                yield return new ValidationResult("A URL da imagem deve ser http(s) ou um caminho iniciado por '/'.", new[] { nameof(ImagemUrl) });
        }
    }
}
