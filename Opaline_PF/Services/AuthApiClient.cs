using Opaline_PF.Models.Api;

namespace Opaline_PF.Services;

/// <summary>Endpoints públicos de autenticação (sem Bearer).</summary>
public class AuthApiClient : ApiClientBase
{
    public AuthApiClient(HttpClient http, ILogger<AuthApiClient> log) : base(http, log) { }

    public Task<ApiResult<AuthResponseDto>> RegistrarAsync(string nome, string email, string senha, CancellationToken ct = default)
        => SendAsync<AuthResponseDto>(HttpMethod.Post, "api/auth/register", new { nome, email, senha }, ct);

    public Task<ApiResult<AuthResponseDto>> LoginAsync(string email, string senha, CancellationToken ct = default)
        => SendAsync<AuthResponseDto>(HttpMethod.Post, "api/auth/login", new { email, senha }, ct);

    public Task<ApiResult<AuthResponseDto>> RenovarAsync(string refreshToken, CancellationToken ct = default)
        => SendAsync<AuthResponseDto>(HttpMethod.Post, "api/auth/refresh", new { refreshToken }, ct);

    public Task<ApiResult<bool>> LogoutAsync(string refreshToken, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Post, "api/auth/logout", new { refreshToken }, ct);
}
