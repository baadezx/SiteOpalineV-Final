using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Models;
using Opaline_PF.Models.Api;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class AccountController : Controller
    {
        private readonly AuthApiClient _auth;
        public AccountController(AuthApiClient auth) => _auth = auth;

        [HttpGet, AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true) return LocalRedirect(Seguro(returnUrl));
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var r = await _auth.LoginAsync(model.Email.Trim(), model.Senha, HttpContext.RequestAborted);
            if (!r.Success)
            {
                ModelState.AddModelError(string.Empty, r.Error ?? "Não foi possível entrar.");
                model.Senha = string.Empty;
                return View(model);
            }

            await EntrarAsync(r.Data!);
            return LocalRedirect(Seguro(model.ReturnUrl));
        }

        [HttpGet, AllowAnonymous]
        public IActionResult Register(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true) return LocalRedirect(Seguro(returnUrl));
            return View(new RegisterViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var r = await _auth.RegistrarAsync(model.Nome.Trim(), model.Email.Trim(), model.Senha, HttpContext.RequestAborted);
            if (!r.Success)
            {
                foreach (var erro in r.Errors) ModelState.AddModelError(string.Empty, erro);
                model.Senha = model.ConfirmarSenha = string.Empty;
                return View(model);
            }

            await EntrarAsync(r.Data!);
            TempData["Sucesso"] = "Conta criada com sucesso. Bem-vinda à Opaline!";
            return LocalRedirect(Seguro(model.ReturnUrl));
        }

        // POST: revoga o refresh token na API e remove o cookie.
        [HttpPost, Authorize]
        public async Task<IActionResult> Logout()
        {
            var refresh = await HttpContext.GetTokenAsync(AuthConstants.Scheme, "refresh_token");
            if (!string.IsNullOrEmpty(refresh))
                await _auth.LogoutAsync(refresh, CancellationToken.None); // melhor esforço: o cookie sai de qualquer forma
            await HttpContext.SignOutAsync(AuthConstants.Scheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet, AllowAnonymous]
        public IActionResult AcessoNegado() => View();

        private async Task EntrarAsync(AuthResponseDto dados)
        {
            var u = dados.Usuario;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, u.Id),
                new(ClaimTypes.Name, u.Email),
                new(ClaimTypes.Email, u.Email),
                new("nome", string.IsNullOrWhiteSpace(u.Nome) ? u.Email : u.Nome!)
            };
            claims.AddRange(u.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthConstants.Scheme, ClaimTypes.Name, ClaimTypes.Role));

            var props = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(dados.RefreshTokenExpiraEm, DateTimeKind.Utc))
            };
            props.StoreTokens(new[]
            {
                new AuthenticationToken { Name = "access_token", Value = dados.AccessToken },
                new AuthenticationToken { Name = "refresh_token", Value = dados.RefreshToken },
                new AuthenticationToken { Name = "expires_at", Value = new DateTimeOffset(DateTime.SpecifyKind(dados.AccessTokenExpiraEm, DateTimeKind.Utc)).ToString("o", CultureInfo.InvariantCulture) }
            });
            await HttpContext.SignInAsync(AuthConstants.Scheme, principal, props);
        }

        private string Seguro(string? returnUrl) => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Home")!;
    }
}
