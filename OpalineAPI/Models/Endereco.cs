namespace OpalineAPI.Models;

public class Endereco
{
    public Guid Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public Usuario? Usuario { get; set; }

    public string Identificacao { get; set; } = string.Empty;   // ex.: "Casa", "Trabalho"
    public string Cep { get; set; } = string.Empty;             // somente dígitos (8)
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string? Complemento { get; set; }
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;          // UF (2)
    public DateTime DataCriacao { get; set; }
}
