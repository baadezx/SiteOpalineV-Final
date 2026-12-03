using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpalineAPI.Data;
using OpalineAPI.Dtos;
using OpalineAPI.Models;

namespace OpalineAPI.Services;

/// <summary>Opções iniciais (appsettings "Frete:Opcoes"): usadas SOMENTE para popular a tabela na primeira execução. Depois, o admin edita pelo painel.</summary>
public class FreteOpcaoConfig
{
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int PrazoDias { get; set; }
}

public class FreteOptions
{
    public const string Section = "Frete";
    public List<FreteOpcaoConfig> Opcoes { get; set; } = new();
}

/// <summary>
/// Frete por regras cadastradas no banco e editáveis pelo administrador. Não há integração com transportadora.
/// O servidor sempre valida a opção escolhida; o valor enviado pelo client nunca é aceito.
/// </summary>
public class FreteService
{
    private readonly AppDbContext _db;
    private readonly FreteOptions _seed;

    public FreteService(AppDbContext db, IOptions<FreteOptions> seed)
    {
        _db = db;
        _seed = seed.Value;
    }

    public async Task<List<FreteOpcaoResponse>> ListarAtivasAsync(CancellationToken ct = default)
        => (await _db.FreteOpcoes.AsNoTracking().Where(f => f.Ativo).OrderBy(f => f.Valor).ThenBy(f => f.PrazoDias).ToListAsync(ct))
            .Select(f => new FreteOpcaoResponse(f.Codigo, f.Nome, f.Valor, f.PrazoDias)).ToList();

    public async Task<FreteOpcaoResponse?> ObterAtivoAsync(string codigo, CancellationToken ct = default)
    {
        var f = await _db.FreteOpcoes.AsNoTracking().FirstOrDefaultAsync(x => x.Ativo && x.Codigo == codigo, ct);
        return f == null ? null : new FreteOpcaoResponse(f.Codigo, f.Nome, f.Valor, f.PrazoDias);
    }

    public async Task SemearAsync(CancellationToken ct = default)
    {
        if (await _db.FreteOpcoes.AnyAsync(ct)) return;
        foreach (var o in _seed.Opcoes.Where(o => !string.IsNullOrWhiteSpace(o.Codigo) && o.Valor >= 0 && o.PrazoDias > 0))
            _db.FreteOpcoes.Add(new FreteOpcao { Id = Guid.NewGuid(), Codigo = o.Codigo.Trim().ToLowerInvariant(), Nome = o.Nome, Valor = o.Valor, PrazoDias = o.PrazoDias, Ativo = true });
        await _db.SaveChangesAsync(ct);
    }
}
