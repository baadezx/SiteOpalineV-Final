using System.Text.Json;

namespace Opaline_PF.Services;

public class CartItem
{
    public Guid ProdutoId { get; set; }
    public int Quantidade { get; set; }
}

/// <summary>
/// Sacola em cookie HttpOnly (30 dias): persiste para visitantes e logados. Guarda só Id + quantidade;
/// preço e estoque são sempre lidos da API.
/// </summary>
public class CartService
{
    private const string CookieName = "opaline.cart";
    public const int MaxItens = 30;
    public const int MaxPorItem = 99;

    private readonly IHttpContextAccessor _accessor;
    private List<CartItem>? _items;

    public CartService(IHttpContextAccessor accessor) => _accessor = accessor;

    public IReadOnlyList<CartItem> Items => Load();
    public int Count => Load().Sum(i => i.Quantidade);

    public int Quantidade(Guid produtoId) => Load().FirstOrDefault(i => i.ProdutoId == produtoId)?.Quantidade ?? 0;

    /// <summary>Define a quantidade (0 ou menos remove).</summary>
    public void Set(Guid produtoId, int quantidade)
    {
        var items = Load();
        var existing = items.FirstOrDefault(i => i.ProdutoId == produtoId);

        if (quantidade <= 0)
        {
            if (existing != null) items.Remove(existing);
        }
        else if (existing != null)
        {
            existing.Quantidade = Math.Min(quantidade, MaxPorItem);
        }
        else if (items.Count < MaxItens)
        {
            items.Add(new CartItem { ProdutoId = produtoId, Quantidade = Math.Min(quantidade, MaxPorItem) });
        }
        Save();
    }

    public void Remove(Guid produtoId) => Set(produtoId, 0);

    public void Clear()
    {
        _items = new List<CartItem>();
        _accessor.HttpContext?.Response.Cookies.Delete(CookieName);
    }

    private List<CartItem> Load()
    {
        if (_items != null) return _items;

        var list = new List<CartItem>();
        var raw = _accessor.HttpContext?.Request.Cookies[CookieName];
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<CartItem>>(raw);
                if (parsed != null)
                {
                    foreach (var item in parsed)
                    {
                        if (item.ProdutoId == Guid.Empty || item.Quantidade <= 0) continue;
                        if (list.Any(i => i.ProdutoId == item.ProdutoId)) continue;
                        if (list.Count >= MaxItens) break;
                        list.Add(new CartItem { ProdutoId = item.ProdutoId, Quantidade = Math.Min(item.Quantidade, MaxPorItem) });
                    }
                }
            }
            catch (JsonException) { /* cookie corrompido: sacola vazia */ }
        }
        _items = list;
        return list;
    }

    private void Save()
    {
        var ctx = _accessor.HttpContext;
        if (ctx == null) return;
        var items = Load();
        if (items.Count == 0)
        {
            ctx.Response.Cookies.Delete(CookieName);
            return;
        }
        ctx.Response.Cookies.Append(CookieName, JsonSerializer.Serialize(items), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = ctx.Request.IsHttps,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }
}
