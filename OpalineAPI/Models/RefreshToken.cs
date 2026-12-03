namespace OpalineAPI.Models;

/// <summary>Refresh token guardado apenas como hash (SHA-256). Rotação a cada uso; revogável.</summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public Usuario? Usuario { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
    public DateTime ExpiraEm { get; set; }
    public DateTime? RevogadoEm { get; set; }
    public string? SubstituidoPorHash { get; set; }

    public bool Ativo => RevogadoEm == null && ExpiraEm > DateTime.UtcNow;
}
