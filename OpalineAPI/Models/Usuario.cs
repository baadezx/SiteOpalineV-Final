using Microsoft.AspNetCore.Identity;

namespace OpalineAPI.Models;

/// <summary>Usuário da loja (ASP.NET Identity). Senhas são protegidas pelo Identity (hash PBKDF2).</summary>
public class Usuario : IdentityUser
{
    public string? Nome { get; set; }
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}
