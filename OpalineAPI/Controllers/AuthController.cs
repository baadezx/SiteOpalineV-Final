using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpalineAPI.Dtos;
using OpalineAPI.Models;
using OpalineAPI.Services;

namespace OpalineAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<Usuario> _users;
        private readonly TokenService _tokens;

        public AuthController(UserManager<Usuario> users, TokenService tokens)
        {
            _users = users;
            _tokens = tokens;
        }

        // POST api/auth/register — cria a conta (papel "Cliente") e já devolve os tokens.
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct)
        {
            var email = req.Email.Trim();
            var user = new Usuario { UserName = email, Email = email, Nome = req.Nome.Trim(), DataCriacao = DateTime.UtcNow };

            var result = await _users.CreateAsync(user, req.Senha);
            if (!result.Succeeded)
                return BadRequest(new { erros = result.Errors.Select(e => e.Description) });

            await _users.AddToRoleAsync(user, "Cliente");
            return StatusCode(StatusCodes.Status201Created, await _tokens.EmitirAsync(user, ct));
        }

        // POST api/auth/login — valida credenciais (com bloqueio por tentativas) e emite JWT + refresh token.
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
        {
            var user = await _users.FindByEmailAsync(req.Email.Trim());
            if (user == null) return Unauthorized(new { erro = "E-mail ou senha incorretos." });

            if (await _users.IsLockedOutAsync(user))
                return StatusCode(StatusCodes.Status423Locked, new { erro = "Muitas tentativas incorretas. Tente novamente em alguns minutos." });

            if (!await _users.CheckPasswordAsync(user, req.Senha))
            {
                await _users.AccessFailedAsync(user);
                return Unauthorized(new { erro = "E-mail ou senha incorretos." });
            }

            await _users.ResetAccessFailedCountAsync(user);
            return Ok(await _tokens.EmitirAsync(user, ct));
        }

        // POST api/auth/refresh — rotação: o refresh token enviado é invalidado e um novo par é devolvido.
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest req, CancellationToken ct)
        {
            var resposta = await _tokens.RenovarAsync(req.RefreshToken, ct);
            return resposta == null ? Unauthorized(new { erro = "Sessão expirada. Entre novamente." }) : Ok(resposta);
        }

        // POST api/auth/logout — revoga o refresh token informado.
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshRequest req, CancellationToken ct)
        {
            await _tokens.RevogarAsync(req.RefreshToken, ct);
            return NoContent();
        }

        // GET api/auth/me — dados do usuário autenticado (exige JWT válido).
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var id = User.FindFirstValue("sub");
            var user = id == null ? null : await _users.FindByIdAsync(id);
            if (user == null) return Unauthorized();
            return Ok(new UsuarioResponse(user.Id, user.Email ?? string.Empty, user.Nome, await _users.GetRolesAsync(user)));
        }
    }
}
