using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Models;
using Opaline_PF.Models.Api;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class CheckoutController : Controller
    {
        private readonly OpalineApiClient _api;
        private readonly CartService _cart;
        private readonly CarrinhoBuilder _builder;

        public CheckoutController(OpalineApiClient api, CartService cart, CarrinhoBuilder builder)
        {
            _api = api;
            _cart = cart;
            _builder = builder;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var carrinho = await _builder.BuildAsync(ct);
            var redirecionamento = ValidarCarrinho(carrinho);
            if (redirecionamento != null) return redirecionamento;

            var vm = await MontarAsync(carrinho, ct);
            if (vm == null) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            if (vm.Erro == null && vm.Enderecos.Count == 1) vm.EnderecoId = vm.Enderecos[0].Id;
            if (vm.Erro == null && vm.FreteOpcoes.Count == 1) vm.FreteCodigo = vm.FreteOpcoes[0].Codigo;
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Finalizar(Guid? enderecoId, string? freteCodigo, string? metodoPagamento)
        {
            var ct = CancellationToken.None;
            var carrinho = await _builder.BuildAsync(ct);
            var redirecionamento = ValidarCarrinho(carrinho);
            if (redirecionamento != null) return redirecionamento;

            var vm = await MontarAsync(carrinho, ct);
            if (vm == null) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            vm.EnderecoId = enderecoId;
            vm.FreteCodigo = freteCodigo;
            vm.MetodoPagamento = metodoPagamento;
            if (vm.Erro != null) return View("Index", vm);

            if (!enderecoId.HasValue || vm.Enderecos.All(e => e.Id != enderecoId.Value))
                return Erro(vm, "Escolha o endereço de entrega.");
            if (string.IsNullOrWhiteSpace(freteCodigo) || vm.FreteSelecionado == null)
                return Erro(vm, "Escolha uma opção de entrega.");
            if (string.IsNullOrWhiteSpace(metodoPagamento) || !CheckoutViewModel.Metodos.Contains(metodoPagamento))
                return Erro(vm, "Escolha uma forma de pagamento para continuar.");

            // Um único pedido com todos os itens: a API valida, baixa o estoque e grava tudo numa transação (tudo ou nada).
            // Só enviamos ids e quantidades: preços, frete e totais são calculados pelo servidor.
            var resultado = await _api.CriarPedidoAsync(new CriarPedidoRequest
            {
                Itens = carrinho.Itens.Select(i => new ItemPedidoRequest { ProdutoId = i.Produto.Id, Quantidade = i.Quantidade }).ToList(),
                EnderecoId = enderecoId.Value,
                FreteCodigo = freteCodigo,
                MetodoPagamento = metodoPagamento
            }, ct);

            if (resultado.Unauthorized) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Checkout") });
            if (!resultado.Success)
                return Erro(vm, resultado.Error + " Nada foi cobrado nem reservado; revise sua sacola e tente novamente.");

            _cart.Clear();
            return RedirectToAction(nameof(Sucesso), new { id = resultado.Data!.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Sucesso(Guid id, CancellationToken ct)
        {
            var r = await _api.GetPedidoAsync(id, ct); // a API só devolve pedidos do usuário autenticado
            if (r.Unauthorized) return RedirectToAction("Login", "Account");
            if (!r.Success) return RedirectToAction("Pedidos", "Conta");
            return View(r.Data!);
        }

        private IActionResult Erro(CheckoutViewModel vm, string mensagem)
        {
            vm.Erro = mensagem;
            return View("Index", vm);
        }

        /// <summary>Carrega endereços e opções de frete. Retorna null se a sessão não vale mais na API.</summary>
        private async Task<CheckoutViewModel?> MontarAsync(CarrinhoViewModel carrinho, CancellationToken ct)
        {
            var enderecosTask = _api.GetEnderecosAsync(ct);
            var freteTask = _api.GetFreteOpcoesAsync(ct);
            await Task.WhenAll(enderecosTask, freteTask);
            var enderecos = await enderecosTask;
            var frete = await freteTask;

            if (enderecos.Unauthorized) return null;

            var vm = new CheckoutViewModel { Carrinho = carrinho, Email = User.Identity?.Name ?? string.Empty };
            if (!enderecos.Success) vm.Erro = enderecos.Error;
            else vm.Enderecos = enderecos.Data!;
            if (!frete.Success) vm.Erro ??= frete.Error;
            else vm.FreteOpcoes = frete.Data!;
            if (vm.Erro == null && vm.FreteOpcoes.Count == 0)
                vm.Erro = "Nenhuma opção de entrega está configurada na loja no momento. Tente novamente mais tarde.";
            return vm;
        }

        private IActionResult? ValidarCarrinho(CarrinhoViewModel carrinho)
        {
            if (carrinho.ErroApi != null)
            {
                TempData["Erro"] = carrinho.ErroApi;
                return RedirectToAction("Index", "Carrinho");
            }
            if (carrinho.Itens.Count == 0)
            {
                TempData["Aviso"] = "Sua sacola está vazia.";
                return RedirectToAction("Index", "Carrinho");
            }
            if (!carrinho.PodeFinalizar)
            {
                TempData["Erro"] = "Revise sua sacola: há itens indisponíveis ou acima do estoque.";
                return RedirectToAction("Index", "Carrinho");
            }
            return null;
        }
    }
}
