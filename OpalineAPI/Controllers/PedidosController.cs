using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpalineAPI.Dtos;
using OpalineAPI.Services;

namespace OpalineAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/pedidos")]
    public class PedidosController : ControllerBase
    {
        private readonly PedidoService _pedidos;
        public PedidosController(PedidoService pedidos) => _pedidos = pedidos;

        private string UserId => User.FindFirstValue("sub")!;

        // POST api/pedidos — cria um pedido com vários itens em uma transação.
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarPedidoRequest req, CancellationToken ct)
        {
            var r = await _pedidos.CriarAsync(UserId, req, ct);
            if (!r.Ok) return StatusCode(r.Status, new { erro = r.Erro });
            return CreatedAtAction(nameof(Obter), new { id = r.Pedido!.Id }, PedidoResponse.De(r.Pedido));
        }

        // GET api/pedidos — somente os pedidos do usuário autenticado.
        [HttpGet]
        public async Task<IActionResult> Listar(CancellationToken ct)
            => Ok((await _pedidos.ListarDoUsuarioAsync(UserId, ct)).Select(PedidoResponse.De));

        // GET api/pedidos/admin — todos os pedidos (somente Admin).
        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public async Task<IActionResult> ListarTodos(CancellationToken ct)
            => Ok((await _pedidos.ListarTodosAsync(ct)).Select(PedidoResponse.De));

        // GET api/pedidos/{id} — 404 se o pedido não for do usuário (não revela existência).
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
        {
            var p = await _pedidos.ObterDoUsuarioAsync(UserId, id, ct);
            return p == null ? NotFound() : Ok(PedidoResponse.De(p));
        }

        // POST api/pedidos/{id}/cancelar
        [HttpPost("{id:guid}/cancelar")]
        public async Task<IActionResult> Cancelar(Guid id, CancellationToken ct)
        {
            var r = await _pedidos.CancelarAsync(UserId, id, ct);
            return r.Ok ? Ok(PedidoResponse.De(r.Pedido!)) : StatusCode(r.Status, new { erro = r.Erro });
        }

        // PUT api/pedidos/{id}/status — somente administradores.
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:guid}/status")]
        public async Task<IActionResult> AtualizarStatus(Guid id, [FromBody] AtualizarStatusRequest req, CancellationToken ct)
        {
            var r = await _pedidos.AtualizarStatusAsync(id, req.Status, ct);
            return r.Ok ? Ok(PedidoResponse.De(r.Pedido!)) : StatusCode(r.Status, new { erro = r.Erro });
        }
    }
}
