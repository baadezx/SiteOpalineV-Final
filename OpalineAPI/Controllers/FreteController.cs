using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpalineAPI.Data;
using OpalineAPI.Dtos;
using OpalineAPI.Models;
using OpalineAPI.Services;

namespace OpalineAPI.Controllers
{
    [ApiController]
    [Route("api/frete")]
    public class FreteController : ControllerBase
    {
        private readonly FreteService _frete;
        private readonly AppDbContext _db;
        public FreteController(FreteService frete, AppDbContext db)
        {
            _frete = frete;
            _db = db;
        }

        // GET api/frete/opcoes — opções ATIVAS (público).
        [HttpGet("opcoes")]
        public async Task<IActionResult> Opcoes(CancellationToken ct) => Ok(await _frete.ListarAtivasAsync(ct));

        // ---- Administração ----
        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public async Task<IActionResult> Todas(CancellationToken ct)
            => Ok((await _db.FreteOpcoes.AsNoTracking().OrderBy(f => f.Valor).ToListAsync(ct)).Select(FreteOpcaoAdminResponse.De));

        [Authorize(Roles = "Admin")]
        [HttpGet("admin/{id:guid}")]
        public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
        {
            var f = await _db.FreteOpcoes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            return f == null ? NotFound() : Ok(FreteOpcaoAdminResponse.De(f));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("admin")]
        public async Task<IActionResult> Criar([FromBody] FreteOpcaoRequest req, CancellationToken ct)
        {
            var codigo = req.Codigo.Trim().ToLowerInvariant();
            if (await _db.FreteOpcoes.AnyAsync(f => f.Codigo == codigo, ct)) return Conflict(new { erro = "Já existe uma opção com este código." });
            var f = new FreteOpcao { Id = Guid.NewGuid(), Codigo = codigo, Nome = req.Nome.Trim(), Valor = req.Valor, PrazoDias = req.PrazoDias, Ativo = req.Ativo };
            _db.FreteOpcoes.Add(f);
            await _db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Obter), new { id = f.Id }, FreteOpcaoAdminResponse.De(f));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("admin/{id:guid}")]
        public async Task<IActionResult> Editar(Guid id, [FromBody] FreteOpcaoRequest req, CancellationToken ct)
        {
            var f = await _db.FreteOpcoes.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (f == null) return NotFound();
            var codigo = req.Codigo.Trim().ToLowerInvariant();
            if (await _db.FreteOpcoes.AnyAsync(x => x.Codigo == codigo && x.Id != id, ct)) return Conflict(new { erro = "Já existe uma opção com este código." });
            f.Codigo = codigo; f.Nome = req.Nome.Trim(); f.Valor = req.Valor; f.PrazoDias = req.PrazoDias; f.Ativo = req.Ativo;
            await _db.SaveChangesAsync(ct);
            return Ok(FreteOpcaoAdminResponse.De(f));
        }

        // Pedidos antigos guardam cópia dos dados do frete, então excluir é seguro.
        [Authorize(Roles = "Admin")]
        [HttpDelete("admin/{id:guid}")]
        public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
            => await _db.FreteOpcoes.Where(f => f.Id == id).ExecuteDeleteAsync(ct) == 0 ? NotFound() : NoContent();
    }
}
