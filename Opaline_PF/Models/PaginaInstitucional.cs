namespace Opaline_PF.Models;

public record SecaoInstitucional(string Titulo, string[] Paragrafos, string[]? Itens = null);

public class PaginaInstitucional
{
    public string Titulo { get; init; } = string.Empty;
    public string Resumo { get; init; } = string.Empty;
    /// <summary>Data da última revisão do texto (atualize ao editar).</summary>
    public string UltimaRevisao { get; init; } = string.Empty;
    public List<SecaoInstitucional> Secoes { get; init; } = new();
}
