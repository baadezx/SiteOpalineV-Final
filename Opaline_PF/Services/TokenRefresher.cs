using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;

namespace Opaline_PF.Services;

/// <summary>
/// Roda a cada requisição autenticada: se o access token está perto de expirar, troca-o usando o refresh token
/// (rotação: o novo par substitui o antigo no cookie). Se o refresh falhar/expirar, a sessão é encerrada.
/// </summary>
public static class TokenRefresher
{
    private static readonly TimeSpan Margem = TimeSpan.FromSeconds(30);

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var expiraTexto = context.Properties.GetTokenValue("expires_at");
        var refresh = context.Properties.GetTokenValue("refresh_token");

        if (!DateTimeOffset.TryParse(expiraTexto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expira) || string.IsNullOrEmpty(refresh))
        {
            await Rejeitar(context);
            return;
        }

        if (expira - DateTimeOffset.UtcNow > Margem) return; // ainda válido

        var auth = context.HttpContext.RequestServices.GetRequiredService<AuthApiClient>();
        var resposta = await auth.RenovarAsync(refresh, context.HttpContext.RequestAborted);

        if (!resposta.Success)
        {
            // 401 = refresh inválido/expirado/revogado. Falha de rede: mantém o cookie e deixa a chamada à API decidir.
            if (resposta.Unauthorized) await Rejeitar(context);
            return;
        }

        var dados = resposta.Data!;
        context.Properties.UpdateTokenValue("access_token", dados.AccessToken);
        context.Properties.UpdateTokenValue("refresh_token", dados.RefreshToken);
        context.Properties.UpdateTokenValue("expires_at", new DateTimeOffset(DateTime.SpecifyKind(dados.AccessTokenExpiraEm, DateTimeKind.Utc)).ToString("o", CultureInfo.InvariantCulture));
        context.ShouldRenew = true; // regrava o cookie com os tokens novos
    }

    private static async Task Rejeitar(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(AuthConstants.Scheme);
    }
}
