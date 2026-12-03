using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Models;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    public class HomeController : Controller
    {
        private readonly OpalineApiClient _api;

        public HomeController(OpalineApiClient api) => _api = api;

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var produtosTask = _api.GetProdutosAsync(ct);
            var categoriasTask = _api.GetCategoriasAsync(ct);
            var novidadesTask = _api.GetNovidadesAsync(4, ct);
            var vendidosTask = _api.GetMaisVendidosAsync(4, ct);
            await Task.WhenAll(produtosTask, categoriasTask, novidadesTask, vendidosTask);

            var produtos = await produtosTask;
            var categorias = await categoriasTask;
            var novidades = await novidadesTask;
            var vendidos = await vendidosTask;
            var vm = new HomeViewModel();

            if (!produtos.Success) vm.ErroApi = produtos.Error;
            else vm.Vitrine = produtos.Data!.Where(p => p.Disponivel).OrderBy(p => p.Nome).Take(8).ToList();

            // Somente dados reais da API: sem novidades/vendas, a seção simplesmente não aparece.
            if (novidades.Success) vm.Novidades = novidades.Data!.Where(p => p.Disponivel).ToList();
            if (vendidos.Success) vm.MaisVendidos = vendidos.Data!.Where(p => p.Disponivel).ToList();
            if (categorias.Success) vm.Categorias = categorias.Data!;
            return View(vm);
        }

        public IActionResult Sobre() => View();

        // Links do menu: levam ao catálogo filtrado pela categoria correspondente cadastrada na API.
        public Task<IActionResult> Perfumes(CancellationToken ct) => IrParaCategoria(new[] { "perfum" }, ct);
        public Task<IActionResult> Make(CancellationToken ct) => IrParaCategoria(new[] { "make", "maquiag" }, ct);
        public Task<IActionResult> Kits(CancellationToken ct) => IrParaCategoria(new[] { "kit" }, ct);

        private async Task<IActionResult> IrParaCategoria(string[] termos, CancellationToken ct)
        {
            var resultado = await _api.GetCategoriasAsync(ct);
            if (resultado.Success)
            {
                var categoria = resultado.Data!.FirstOrDefault(c => termos.Any(t => c.Nome.Contains(t, StringComparison.OrdinalIgnoreCase)));
                if (categoria != null) return RedirectToAction("Index", "Catalogo", new { categoria = categoria.Id });
                TempData["Aviso"] = "Essa categoria ainda não está cadastrada na loja. Veja todos os produtos.";
            }
            return RedirectToAction("Index", "Catalogo");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
