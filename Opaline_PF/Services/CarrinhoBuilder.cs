using Opaline_PF.Models;

namespace Opaline_PF.Services;

/// <summary>Monta a sacola cruzando os itens do cookie com os dados atuais da API.</summary>
public class CarrinhoBuilder
{
    private readonly OpalineApiClient _api;
    private readonly CartService _cart;

    public CarrinhoBuilder(OpalineApiClient api, CartService cart)
    {
        _api = api;
        _cart = cart;
    }

    public async Task<CarrinhoViewModel> BuildAsync(CancellationToken ct = default)
    {
        var vm = new CarrinhoViewModel();
        var itens = _cart.Items.ToList();
        if (itens.Count == 0) return vm;

        var resultado = await _api.GetProdutosAsync(ct);
        if (!resultado.Success)
        {
            vm.ErroApi = resultado.Error;
            return vm;
        }

        var produtos = resultado.Data!.ToDictionary(p => p.Id);
        foreach (var item in itens)
        {
            if (!produtos.TryGetValue(item.ProdutoId, out var produto))
            {
                _cart.Remove(item.ProdutoId);
                vm.Removidos++;
                continue;
            }

            var linha = new CarrinhoItemViewModel { Produto = produto, Quantidade = item.Quantidade };
            if (!produto.Disponivel) linha.Aviso = "Produto indisponível no momento.";
            else if (item.Quantidade > produto.QuantidadeMaxima) linha.Aviso = $"Temos apenas {produto.QuantidadeMaxima} unidade(s) em estoque.";
            vm.Itens.Add(linha);
        }
        return vm;
    }
}
