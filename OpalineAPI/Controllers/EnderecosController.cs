using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpalineAPI.Data;
using OpalineAPI.Dtos;
using OpalineAPI.Models;

namespace OpalineAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/enderecos")]
    public class EnderecosController : ControllerBase
    {
        private const int Maximo = 10;
        private readonly AppDbContext _db;
        public EnderecosController(AppDbContext db) => _db = db;

        private string UserId => User.FindFirstValue("sub")!;

        [HttpGet]
        public async Task<IActionResult> Listar(CancellationToken ct)
            => Ok((await _db.Enderecos.AsNoTracking().Where(e => e.UsuarioId == UserId).OrderBy(e => e.DataCriacao).ToListAsync(ct)).Select(EnderecoResponse.De));

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
        {
            var e = await _db.Enderecos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == UserId, ct);
            return e == null ? NotFound() : Ok(EnderecoResponse.De(e));
        }

        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] EnderecoRequest req, CancellationToken ct)
        {
            if (await _db.Enderecos.CountAsync(e => e.UsuarioId == UserId, ct) >= Maximo)
                return Conflict(new { erro = $"Limite de {Maximo} endereços atingido." });

            var e = new Endereco { UsuarioId = UserId, DataCriacao = DateTime.UtcNow };
            Aplicar(e, req);
            _db.Enderecos.Add(e);
            await _db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Obter), new { id = e.Id }, EnderecoResponse.De(e));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Editar(Guid id, [FromBody] EnderecoRequest req, CancellationToken ct)
        {
            var e = await _db.Enderecos.FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == UserId, ct);
            if (e == null) return NotFound();
            Aplicar(e, req);
            await _db.SaveChangesAsync(ct);
            return Ok(EnderecoResponse.De(e));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
        {
            // Pedidos antigos guardam uma cópia do endereço, então remover é seguro.
            var apagados = await _db.Enderecos.Where(x => x.Id == id && x.UsuarioId == UserId).ExecuteDeleteAsync(ct);
            return apagados == 0 ? NotFound() : NoContent();
        }

        private static void Aplicar(Endereco e, EnderecoRequest r)
        {
            e.Identificacao = r.Identificacao.Trim();
            e.Cep = new string(r.Cep.Where(char.IsDigit).ToArray());
            e.Logradouro = r.Logradouro.Trim();
            e.Numero = r.Numero.Trim();
            e.Complemento = string.IsNullOrWhiteSpace(r.Complemento) ? null : r.Complemento.Trim();
            e.Bairro = r.Bairro.Trim();
            e.Cidade = r.Cidade.Trim();
            e.Estado = r.Estado.Trim().ToUpperInvariant();
        }
    }
}
