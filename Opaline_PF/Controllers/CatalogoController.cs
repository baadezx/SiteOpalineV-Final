using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Models;
using Opaline_PF.Models.Api;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    public class CatalogoController : Controller
    {
        private const int PorPagina = 12;
        private readonly OpalineApiClient _api;
        private readonly CartService _cart;

        public CatalogoController(OpalineApiClient api, CartService cart)
        {
            _api = api;
            _cart = cart;
        }

        public async Task<IActionResult> Index(string? q, Guid? categoria, string? ordem, int pagina = 1, CancellationToken ct = default)
        {
            var produtosTask = _api.GetProdutosAsync(ct);
            var categoriasTask = _api.GetCategoriasAsync(ct);
            await Task.WhenAll(produtosTask, categoriasTask);
            var produtos = await produtosTask;
            var categorias = await categoriasTask;

            var vm = new CatalogoViewModel
            {
                Q = q,
                CategoriaId = categoria,
                Ordem = string.IsNullOrWhiteSpace(ordem) ? "nome" : ordem,
                Categorias = categorias.Success ? categorias.Data! : new List<CategoriaDto>()
            };

            if (!produtos.Success)
            {
                vm.ErroApi = produtos.Error;
                return View(vm);
            }

            IEnumerable<ProdutoDto> consulta = produtos.Data!;
            if (categoria.HasValue) consulta = consulta.Where(p => p.CategoriaId == categoria.Value);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var termo = q.Trim();
                consulta = consulta.Where(p => Contem(p.Nome, termo) || Contem(p.Descricao, termo));
            }

            switch (vm.Ordem)
            {
                case "menor-preco": consulta = consulta.OrderBy(p => p.PrecoFinal).ThenBy(p => p.Nome); break;
                case "maior-preco": consulta = consulta.OrderByDescending(p => p.PrecoFinal).ThenBy(p => p.Nome); break;
                case "populares":
                    // Ranking real vindo da API (pedidos não cancelados); produtos sem vendas ficam por último, em ordem alfabética.
                    var ranking = await _api.GetMaisVendidosAsync(50, ct);
                    var posicao = ranking.Success
                        ? ranking.Data!.Select((p, i) => (p.Id, i)).ToDictionary(x => x.Id, x => x.i)
                        : new Dictionary<Guid, int>();
                    consulta = consulta.OrderBy(p => posicao.TryGetValue(p.Id, out var pos) ? pos : int.MaxValue).ThenBy(p => p.Nome);
                    break;
                case "novidades":
                    consulta = consulta.OrderByDescending(p => p.DataCriacao).ThenBy(p => p.Nome);
                    break;
                default:
                    vm.Ordem = "nome";
                    consulta = consulta.OrderBy(p => p.Nome);
                    break;
            }

            var lista = consulta.ToList();
            vm.Total = lista.Count;
            vm.TotalPaginas = Math.Max(1, (int)Math.Ceiling(lista.Count / (double)PorPagina));
            vm.Pagina = Math.Clamp(pagina, 1, vm.TotalPaginas);
            vm.Produtos = lista.Skip((vm.Pagina - 1) * PorPagina).Take(PorPagina).ToList();
            return View(vm);
        }

        public async Task<IActionResult> Detalhes(Guid id, CancellationToken ct)
        {
            var produtoTask = _api.GetProdutoAsync(id, ct);
            var todosTask = _api.GetProdutosAsync(ct);
            await Task.WhenAll(produtoTask, todosTask);
            var produto = await produtoTask;
            var todos = await todosTask;

            if (produto.NotFound)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("NaoEncontrado");
            }
            if (!produto.Success)
            {
                TempData["Erro"] = produto.Error;
                return RedirectToAction(nameof(Index));
            }

            var vm = new ProdutoDetalheViewModel { Produto = produto.Data!, QuantidadeNaSacola = _cart.Quantidade(id) };
            if (todos.Success)
            {
                vm.Relacionados = todos.Data!
                    .Where(p => p.CategoriaId == vm.Produto.CategoriaId && p.Id != id && p.Disponivel)
                    .OrderBy(p => p.Nome).Take(4).ToList();
            }
            return View(vm);
        }

        private static bool Contem(string? texto, string termo)
            => !string.IsNullOrEmpty(texto) &&
               CultureInfo.CurrentCulture.CompareInfo.IndexOf(texto, termo, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
