using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Opaline_PF.Models.Api;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    /// <summary>Painel administrativo. O client só esconde/mostra telas: quem decide é a API (papel Admin no JWT).</summary>
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class AdminController : Controller
    {
        private readonly OpalineApiClient _api;
        public AdminController(OpalineApiClient api) => _api = api;

        private IActionResult SessaoExpirada() => RedirectToAction("Login", "Account", new { returnUrl = Request.Path.Value });

        /// <summary>403 da API = o papel mudou depois do login (o cookie guarda os papéis da hora do login).</summary>
        private IActionResult? Negado<T>(ApiResult<T> r)
        {
            if (r.Unauthorized) return SessaoExpirada();
            if (r.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                TempData["Erro"] = "A API recusou a operação: sua conta não é mais administradora. Saia e entre novamente.";
                return RedirectToAction(nameof(Index));
            }
            return null;
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var produtos = _api.GetProdutosAsync(ct);
            var categorias = _api.GetCategoriasAsync(ct);
            var pedidos = _api.GetPedidosAdminAsync(ct);
            var frete = _api.GetFreteAdminAsync(ct);
            await Task.WhenAll(produtos, categorias, pedidos, frete);
            if ((await pedidos).Unauthorized) return SessaoExpirada();
            ViewData["Produtos"] = (await produtos).Data?.Count;
            ViewData["Categorias"] = (await categorias).Data?.Count;
            ViewData["Pedidos"] = (await pedidos).Data?.Count;
            ViewData["PedidosPendentes"] = (await pedidos).Data?.Count(p => p.Status == "Pendente");
            ViewData["Frete"] = (await frete).Data?.Count;
            return View();
        }

        // ================= Produtos =================
        public async Task<IActionResult> Produtos(CancellationToken ct)
        {
            var r = await _api.GetProdutosAsync(ct);
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View((r.Data ?? new List<ProdutoDto>()).OrderBy(p => p.Nome).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> ProdutoNovo(CancellationToken ct)
        {
            await CarregarCategorias(ct);
            return View("ProdutoForm", new ProdutoForm { Estoque = 0 });
        }

        [HttpPost]
        [RequestSizeLimit(7 * 1024 * 1024)]
        public async Task<IActionResult> ProdutoNovo(ProdutoForm form, IFormFile? imagem)
        {
            await CarregarCategorias(CancellationToken.None);
            if (!ModelState.IsValid) return View("ProdutoForm", form);
            if (!await AplicarImagemAsync(form, imagem)) return View("ProdutoForm", form);
            var r = await _api.CriarProdutoAsync(form);
            var neg = Negado(r); if (neg != null) return neg;
            if (!r.Success) { AddErros(r.Errors); return View("ProdutoForm", form); }
            TempData["Sucesso"] = "Produto criado.";
            return RedirectToAction(nameof(Produtos));
        }

        [HttpGet]
        public async Task<IActionResult> ProdutoEditar(Guid id, CancellationToken ct)
        {
            var r = await _api.GetProdutoAsync(id, ct);
            if (r.NotFound) return NotFound();
            if (!r.Success) { TempData["Erro"] = r.Error; return RedirectToAction(nameof(Produtos)); }
            await CarregarCategorias(ct);
            return View("ProdutoForm", ProdutoForm.De(r.Data!));
        }

        [HttpPost]
        [RequestSizeLimit(7 * 1024 * 1024)]
        public async Task<IActionResult> ProdutoEditar(Guid id, ProdutoForm form, IFormFile? imagem)
        {
            form.Id = id;
            await CarregarCategorias(CancellationToken.None);
            if (!ModelState.IsValid) return View("ProdutoForm", form);
            if (!await AplicarImagemAsync(form, imagem)) return View("ProdutoForm", form);
            var r = await _api.EditarProdutoAsync(id, form);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.NotFound) return NotFound();
            if (!r.Success) { AddErros(r.Errors); return View("ProdutoForm", form); }
            TempData["Sucesso"] = "Produto atualizado.";
            return RedirectToAction(nameof(Produtos));
        }

        [HttpPost]
        public async Task<IActionResult> ProdutoExcluir(Guid id)
        {
            var r = await _api.RemoverProdutoAsync(id);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.Success) TempData["Sucesso"] = "Produto excluído.";
            else TempData["Erro"] = r.StatusCode == System.Net.HttpStatusCode.Conflict
                ? "Este produto já tem pedidos e não pode ser excluído. Zere o estoque para tirá-lo da venda."
                : r.Error;
            return RedirectToAction(nameof(Produtos));
        }

        // ================= Categorias =================
        public async Task<IActionResult> Categorias(CancellationToken ct)
        {
            var r = await _api.GetCategoriasAsync(ct);
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View((r.Data ?? new List<CategoriaDto>()).OrderBy(c => c.Nome).ToList());
        }

        [HttpGet] public IActionResult CategoriaNova() => View("CategoriaForm", new CategoriaForm());

        [HttpPost]
        public async Task<IActionResult> CategoriaNova(CategoriaForm form)
        {
            if (!ModelState.IsValid) return View("CategoriaForm", form);
            var r = await _api.CriarCategoriaAsync(form);
            var neg = Negado(r); if (neg != null) return neg;
            if (!r.Success) { AddErros(r.Errors); return View("CategoriaForm", form); }
            TempData["Sucesso"] = "Categoria criada.";
            return RedirectToAction(nameof(Categorias));
        }

        [HttpGet]
        public async Task<IActionResult> CategoriaEditar(Guid id, CancellationToken ct)
        {
            var r = await _api.GetCategoriasAsync(ct);
            var c = r.Data?.FirstOrDefault(x => x.Id == id);
            if (c == null) return NotFound();
            return View("CategoriaForm", new CategoriaForm { Id = c.Id, Nome = c.Nome, Descricao = c.Descricao });
        }

        [HttpPost]
        public async Task<IActionResult> CategoriaEditar(Guid id, CategoriaForm form)
        {
            form.Id = id;
            if (!ModelState.IsValid) return View("CategoriaForm", form);
            var r = await _api.EditarCategoriaAsync(id, form);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.NotFound) return NotFound();
            if (!r.Success) { AddErros(r.Errors); return View("CategoriaForm", form); }
            TempData["Sucesso"] = "Categoria atualizada.";
            return RedirectToAction(nameof(Categorias));
        }

        [HttpPost]
        public async Task<IActionResult> CategoriaExcluir(Guid id)
        {
            var r = await _api.RemoverCategoriaAsync(id);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.Success) TempData["Sucesso"] = "Categoria excluída.";
            else TempData["Erro"] = r.Error;
            return RedirectToAction(nameof(Categorias));
        }

        // ================= Frete =================
        public async Task<IActionResult> Frete(CancellationToken ct)
        {
            var r = await _api.GetFreteAdminAsync(ct);
            if (r.Unauthorized) return SessaoExpirada();
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View(r.Data ?? new List<FreteAdminDto>());
        }

        [HttpGet] public IActionResult FreteNovo() => View("FreteForm", new FreteForm());

        [HttpPost]
        public async Task<IActionResult> FreteNovo(FreteForm form)
        {
            if (!ModelState.IsValid) return View("FreteForm", form);
            var r = await _api.CriarFreteAsync(form);
            var neg = Negado(r); if (neg != null) return neg;
            if (!r.Success) { AddErros(r.Errors); return View("FreteForm", form); }
            TempData["Sucesso"] = "Opção de entrega criada.";
            return RedirectToAction(nameof(Frete));
        }

        [HttpGet]
        public async Task<IActionResult> FreteEditar(Guid id, CancellationToken ct)
        {
            var r = await _api.GetFreteAdminAsync(id, ct);
            if (r.NotFound) return NotFound();
            if (!r.Success) { TempData["Erro"] = r.Error; return RedirectToAction(nameof(Frete)); }
            return View("FreteForm", FreteForm.De(r.Data!));
        }

        [HttpPost]
        public async Task<IActionResult> FreteEditar(Guid id, FreteForm form)
        {
            form.Id = id;
            if (!ModelState.IsValid) return View("FreteForm", form);
            var r = await _api.EditarFreteAsync(id, form);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.NotFound) return NotFound();
            if (!r.Success) { AddErros(r.Errors); return View("FreteForm", form); }
            TempData["Sucesso"] = "Opção de entrega atualizada. Pedidos já feitos não mudam.";
            return RedirectToAction(nameof(Frete));
        }

        [HttpPost]
        public async Task<IActionResult> FreteExcluir(Guid id)
        {
            var r = await _api.RemoverFreteAsync(id);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.Success) TempData["Sucesso"] = "Opção de entrega excluída.";
            else TempData["Erro"] = r.Error;
            return RedirectToAction(nameof(Frete));
        }

        // ================= Pedidos =================
        public async Task<IActionResult> Pedidos(CancellationToken ct)
        {
            var r = await _api.GetPedidosAdminAsync(ct);
            var neg = Negado(r); if (neg != null) return neg;
            if (!r.Success) ViewData["ErroApi"] = r.Error;
            return View(r.Data ?? new List<PedidoDto>());
        }

        [HttpPost]
        public async Task<IActionResult> PedidoStatus(Guid id, string status)
        {
            var r = await _api.AtualizarStatusPedidoAsync(id, status);
            var neg = Negado(r); if (neg != null) return neg;
            if (r.Success) TempData["Sucesso"] = "Status atualizado.";
            else TempData["Erro"] = r.Error;
            return RedirectToAction(nameof(Pedidos));
        }

        /// <summary>Se o admin escolheu um arquivo, envia à API e usa a URL devolvida. A API valida formato e tamanho de verdade.</summary>
        private async Task<bool> AplicarImagemAsync(ProdutoForm form, IFormFile? imagem)
        {
            if (imagem == null || imagem.Length == 0) return true;
            if (imagem.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(string.Empty, "A imagem deve ter no máximo 5 MB.");
                return false;
            }
            await using var stream = imagem.OpenReadStream();
            var up = await _api.EnviarImagemProdutoAsync(stream, Path.GetFileName(imagem.FileName), imagem.ContentType);
            if (!up.Success)
            {
                AddErros(up.Errors);
                return false;
            }
            form.ImagemUrl = up.Data!.Url;
            return true;
        }

        private async Task CarregarCategorias(CancellationToken ct)
        {
            var r = await _api.GetCategoriasAsync(ct);
            ViewBag.Categorias = (r.Data ?? new List<CategoriaDto>()).OrderBy(c => c.Nome)
                .Select(c => new SelectListItem(c.Nome, c.Id.ToString())).ToList();
        }

        private void AddErros(IEnumerable<string> erros)
        {
            foreach (var e in erros) ModelState.AddModelError(string.Empty, e);
        }
    }
}