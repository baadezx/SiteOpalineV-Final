using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class CarrinhoController : Controller
    {
        private readonly OpalineApiClient _api;
        private readonly CartService _cart;
        private readonly CarrinhoBuilder _builder;

        public CarrinhoController(OpalineApiClient api, CartService cart, CarrinhoBuilder builder)
        {
            _api = api;
            _cart = cart;
            _builder = builder;
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var vm = await _builder.BuildAsync(ct);
            if (vm.Removidos > 0) TempData["Aviso"] = "Alguns produtos da sua sacola não estão mais disponíveis e foram removidos.";
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Adicionar(Guid produtoId, int quantidade = 1, string? returnUrl = null, CancellationToken ct = default)
        {
            var resultado = await _api.GetProdutoAsync(produtoId, ct);
            if (!resultado.Success)
            {
                TempData["Erro"] = resultado.NotFound ? "Produto não encontrado." : resultado.Error;
                return Voltar(returnUrl);
            }

            var produto = resultado.Data!;
            if (!produto.Disponivel)
            {
                TempData["Erro"] = $"{produto.Nome} está indisponível no momento.";
                return Voltar(returnUrl);
            }

            quantidade = Math.Clamp(quantidade, 1, CartService.MaxPorItem);
            var total = _cart.Quantidade(produtoId) + quantidade;

            if (total > produto.QuantidadeMaxima)
            {
                total = produto.QuantidadeMaxima;
                TempData["Aviso"] = $"Limitamos {produto.Nome} a {produto.QuantidadeMaxima} unidade(s), o estoque disponível.";
            }
            else
            {
                TempData["Sucesso"] = $"{produto.Nome} foi adicionado à sua sacola.";
            }
            _cart.Set(produtoId, total);
            return Voltar(returnUrl);
        }

        [HttpPost]
        public async Task<IActionResult> Atualizar(Guid produtoId, int quantidade, CancellationToken ct = default)
        {
            if (quantidade <= 0)
            {
                _cart.Remove(produtoId);
                return RedirectToAction(nameof(Index));
            }

            var resultado = await _api.GetProdutoAsync(produtoId, ct);
            if (resultado.Success)
            {
                var maximo = resultado.Data!.QuantidadeMaxima;
                if (maximo <= 0)
                {
                    _cart.Remove(produtoId);
                    TempData["Erro"] = $"{resultado.Data.Nome} está indisponível e foi removido da sacola.";
                    return RedirectToAction(nameof(Index));
                }
                if (quantidade > maximo)
                {
                    quantidade = maximo;
                    TempData["Aviso"] = $"Só temos {maximo} unidade(s) de {resultado.Data.Nome} em estoque.";
                }
            }
            else if (resultado.NotFound)
            {
                _cart.Remove(produtoId);
                TempData["Erro"] = "Este produto não está mais disponível e foi removido da sacola.";
                return RedirectToAction(nameof(Index));
            }

            _cart.Set(produtoId, quantidade);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Remover(Guid produtoId)
        {
            _cart.Remove(produtoId);
            TempData["Sucesso"] = "Item removido da sacola.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Limpar()
        {
            _cart.Clear();
            return RedirectToAction(nameof(Index));
        }

        private IActionResult Voltar(string? returnUrl)
            => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
