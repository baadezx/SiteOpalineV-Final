using Microsoft.AspNetCore.Mvc;
using Opaline_PF.Services;

namespace Opaline_PF.Controllers
{
    public class InstitucionalController : Controller
    {
        [Route("privacidade")]
        public IActionResult Privacidade() => View("Pagina", ConteudoInstitucional.Privacidade);

        [Route("trocas-e-devolucoes")]
        public IActionResult Trocas() => View("Pagina", ConteudoInstitucional.Trocas);

        [Route("termos-de-uso")]
        public IActionResult Termos() => View("Pagina", ConteudoInstitucional.Termos);
    }
}
