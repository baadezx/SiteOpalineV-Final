using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpalineAPI.Data;
using OpalineAPI.Dtos;
using OpalineAPI.Models;

namespace OpalineAPI.Services;

/// <summary>
/// Emite JWT de acesso (curta duração) + refresh token opaco (aleatório, guardado só como hash SHA-256,
/// com rotação a cada uso e revogação). Reuso de um refresh token já rotacionado revoga todos os tokens do usuário.
/// </summary>
public class TokenService
{
    private readonly JwtOptions _opt;
    private readonly AppDbContext _db;
    private readonly UserManager<Usuario> _users;

    public TokenService(IOptions<JwtOptions> opt, AppDbContext db, UserManager<Usuario> users)
    {
        _opt = opt.Value;
        _db = db;
        _users = users;
    }

    public async Task<AuthResponse> EmitirAsync(Usuario user, CancellationToken ct = default)
    {
        var roles = await _users.GetRolesAsync(user);
        var (access, accessExp) = CriarJwt(user, roles);
        var (refresh, refreshExp) = await CriarRefreshAsync(user.Id, ct);
        return new AuthResponse(access, accessExp, refresh, refreshExp,
            new UsuarioResponse(user.Id, user.Email ?? string.Empty, user.Nome, roles));
    }

    /// <summary>Troca um refresh token válido por um novo par de tokens (rotação). Retorna null se inválido.</summary>
    public async Task<AuthResponse?> RenovarAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var atual = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (atual == null) return null;

        if (atual.RevogadoEm != null)
        {
            // Token já usado/revogado. Se foi rotacionado há segundos, é uma corrida legítima entre requisições
            // paralelas: apenas recusa. Caso contrário, trata como roubo e derruba todas as sessões do usuário.
            var corrida = atual.SubstituidoPorHash != null && DateTime.UtcNow - atual.RevogadoEm.Value < TimeSpan.FromSeconds(10);
            if (!corrida) await RevogarTodosAsync(atual.UsuarioId, ct);
            return null;
        }
        if (atual.ExpiraEm <= DateTime.UtcNow) return null;

        var user = await _users.FindByIdAsync(atual.UsuarioId);
        if (user == null || (user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow)) return null;

        var roles = await _users.GetRolesAsync(user);
        var (access, accessExp) = CriarJwt(user, roles);
        var (novo, novoExp) = GerarRefresh();
        var novoHash = Hash(novo);

        atual.RevogadoEm = DateTime.UtcNow;
        atual.SubstituidoPorHash = novoHash;
        _db.RefreshTokens.Add(new RefreshToken { UsuarioId = user.Id, TokenHash = novoHash, CriadoEm = DateTime.UtcNow, ExpiraEm = novoExp });
        await _db.SaveChangesAsync(ct);

        return new AuthResponse(access, accessExp, novo, novoExp,
            new UsuarioResponse(user.Id, user.Email ?? string.Empty, user.Nome, roles));
    }

    public async Task RevogarAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevogadoEm == null, ct);
        if (token == null) return;
        token.RevogadoEm = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevogarTodosAsync(string userId, CancellationToken ct = default)
    {
        await _db.RefreshTokens
            .Where(t => t.UsuarioId == userId && t.RevogadoEm == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevogadoEm, (DateTime?)DateTime.UtcNow), ct);
    }

    private (string Token, DateTime ExpiraEm) CriarJwt(Usuario user, IList<string> roles)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opt.AccessTokenMinutes);
        var claims = new List<System.Security.Claims.Claim>
        {
            new("sub", user.Id),
            new("email", user.Email ?? string.Empty),
            new("name", string.IsNullOrWhiteSpace(user.Nome) ? (user.Email ?? string.Empty) : user.Nome!),
            new("jti", Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(r => new System.Security.Claims.Claim("role", r)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _opt.Issuer,
            Audience = _opt.Audience,
            Subject = new System.Security.Claims.ClaimsIdentity(claims),
            NotBefore = DateTime.UtcNow,
            Expires = expira,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key)), SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }

    private async Task<(string Token, DateTime ExpiraEm)> CriarRefreshAsync(string userId, CancellationToken ct)
    {
        var (token, expira) = GerarRefresh();
        _db.RefreshTokens.Add(new RefreshToken { UsuarioId = userId, TokenHash = Hash(token), CriadoEm = DateTime.UtcNow, ExpiraEm = expira });
        await _db.SaveChangesAsync(ct);
        return (token, expira);
    }

    private (string Token, DateTime ExpiraEm) GerarRefresh()
        => (Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)).Replace('+', '-').Replace('/', '_').TrimEnd('='),
            DateTime.UtcNow.AddDays(_opt.RefreshTokenDays));

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
