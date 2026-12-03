using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace Opaline_PF.Services;

/// <summary>Anexa o access token (guardado no cookie HttpOnly criptografado) às chamadas à API. O browser nunca vê o token.</summary>
public class BearerTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _accessor;
    public BearerTokenHandler(IHttpContextAccessor accessor) => _accessor = accessor;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var ctx = _accessor.HttpContext;
        if (ctx != null && request.Headers.Authorization == null)
        {
            var token = await ctx.GetTokenAsync(AuthConstants.Scheme, "access_token");
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return await base.SendAsync(request, ct);
    }
}
