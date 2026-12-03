using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OpalineAPI.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/imagens")]
    public class ImagensController : ControllerBase
    {
        private const long MaxBytes = 5 * 1024 * 1024;
        private readonly IWebHostEnvironment _env;
        public ImagensController(IWebHostEnvironment env) => _env = env;

        [HttpPost("produto")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> EnviarProduto([FromForm] IFormFile arquivo, CancellationToken ct)
        {
            if (arquivo == null || arquivo.Length == 0) return BadRequest(new { erro = "Nenhum arquivo enviado." });
            if (arquivo.Length > MaxBytes) return BadRequest(new { erro = "A imagem deve ter no máximo 5 MB." });

            var cabecalho = new byte[12];
            await using (var leitura = arquivo.OpenReadStream())
            {
                var lidos = await leitura.ReadAsync(cabecalho.AsMemory(0, 12), ct);
                if (lidos < 12) return BadRequest(new { erro = "Arquivo de imagem inválido." });
            }
            var extensao = Detectar(cabecalho);
            if (extensao == null) return BadRequest(new { erro = "Formato não suportado. Use JPG, PNG, WEBP ou GIF." });

            var pasta = Path.Combine(_env.ContentRootPath, "uploads", "produtos");
            Directory.CreateDirectory(pasta);
            var nome = $"{Guid.NewGuid():N}{extensao}";
            await using (var saida = System.IO.File.Create(Path.Combine(pasta, nome)))
                await arquivo.CopyToAsync(saida, ct);

            return Ok(new { url = $"/uploads/produtos/{nome}" });
        }

        private static string? Detectar(byte[] b)
        {
            if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38) return ".gif";
            if (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return ".webp";
            return null;
        }
    }
}