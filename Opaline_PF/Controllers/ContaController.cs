using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Models;
using Opaline_PF.Models.Api;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ContaController : Controller
    {
        private readonly OpalineApiClient _api;
        public ContaController(OpalineApiClient api) => _api = api;

        private IActionResult SessaoExpirada() => RedirectToAction("Login", "Account", new { returnUrl = Request.Path.Value });

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var pedidosTask = _api.GetPedidosAsync(ct);
            var enderecosTask = _api.GetEnderecosAsync(ct);
            await Task.WhenAll(pedidosTask, enderecosTask);
            var pedidos = await pedidosTask;
            var enderecos = await enderecosTask;
            if (pedidos.Unauthorized || enderecos.Unauthorized) return SessaoExpirada();

            return View(new ContaViewModel
            {
                Nome = User.FindFirst("nome")?.Value ?? string.Empty,
                Email = User.Identity?.Name ?? string.Empty,
                TotalPedidos = pedidos.Success ? pedidos.Data!.Count : 0,
                TotalEnderecos = enderecos.Success ? enderecos.Data!.Count : 0
            });
        }

        // ---------- Pedidos ----------
        public async Task<IActionResult> Pedidos(CancellationToken ct)
        {
            var r = await _api.GetPedidosAsync(ct);
            if (r.Unauthorized) return SessaoExpirada();
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View(r.Success ? r.Data! : new List<PedidoDto>());
        }

        public async Task<IActionResult> Pedido(Guid id, CancellationToken ct)
        {
            var r = await _api.GetPedidoAsync(id, ct); // 404 também quando o pedido é de outro usuário
            if (r.Unauthorized) return SessaoExpirada();
            if (r.NotFound) return NotFound();
            if (!r.Success)
            {
                TempData["Erro"] = r.Error;
                return RedirectToAction(nameof(Pedidos));
            }
            return View(r.Data!);
        }

        [HttpPost]
        public async Task<IActionResult> Cancelar(Guid id)
        {
            var r = await _api.CancelarPedidoAsync(id, CancellationToken.None);
            if (r.Unauthorized) return SessaoExpirada();
            if (r.Success) TempData["Sucesso"] = "Pedido cancelado.";
            else TempData["Erro"] = r.Error;
            return RedirectToAction(nameof(Pedido), new { id });
        }

        // ---------- Endereços ----------
        public async Task<IActionResult> Enderecos(CancellationToken ct)
        {
            var r = await _api.GetEnderecosAsync(ct);
            if (r.Unauthorized) return SessaoExpirada();
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View(new EnderecosViewModel { Enderecos = r.Success ? r.Data! : new List<EnderecoDto>() });
        }

        [HttpGet]
        public IActionResult EnderecoNovo(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View("EnderecoForm", new EnderecoForm());
        }

        [HttpPost]
        public async Task<IActionResult> EnderecoNovo(EnderecoForm form, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View("EnderecoForm", form);

            var r = await _api.CriarEnderecoAsync(form, CancellationToken.None);
            if (r.Unauthorized) return SessaoExpirada();
            if (!r.Success)
            {
                foreach (var erro in r.Errors) ModelState.AddModelError(string.Empty, erro);
                return View("EnderecoForm", form);
            }
            TempData["Sucesso"] = "Endereço salvo.";
            return Voltar(returnUrl);
        }

        [HttpGet]
        public async Task<IActionResult> EnderecoEditar(Guid id, string? returnUrl = null, CancellationToken ct = default)
        {
            var r = await _api.GetEnderecoAsync(id, ct);
            if (r.Unauthorized) return SessaoExpirada();
            if (!r.Success) return r.NotFound ? NotFound() : RedirectToAction(nameof(Enderecos));
            ViewData["ReturnUrl"] = returnUrl;
            return View("EnderecoForm", EnderecoForm.De(r.Data!));
        }

        [HttpPost]
        public async Task<IActionResult> EnderecoEditar(Guid id, EnderecoForm form, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            form.Id = id;
            if (!ModelState.IsValid) return View("EnderecoForm", form);

            var r = await _api.EditarEnderecoAsync(id, form, CancellationToken.None);
            if (r.Unauthorized) return SessaoExpirada();
            if (r.NotFound) return NotFound();
            if (!r.Success)
            {
                foreach (var erro in r.Errors) ModelState.AddModelError(string.Empty, erro);
                return View("EnderecoForm", form);
            }
            TempData["Sucesso"] = "Endereço atualizado.";
            return Voltar(returnUrl);
        }

        [HttpPost]
        public async Task<IActionResult> EnderecoRemover(Guid id)
        {
            var r = await _api.RemoverEnderecoAsync(id, CancellationToken.None);
            if (r.Unauthorized) return SessaoExpirada();
            if (r.Success) TempData["Sucesso"] = "Endereço removido.";
            else TempData["Erro"] = r.Error;
            return RedirectToAction(nameof(Enderecos));
        }

        private IActionResult Voltar(string? returnUrl)
            => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Enderecos));
    }
}
