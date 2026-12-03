using Opaline_PF.Models.Api;

namespace Opaline_PF.Services;

/// <summary>Chamadas à API (produtos/categorias públicos; frete, endereços e pedidos autenticados via BearerTokenHandler).</summary>
public class OpalineApiClient : ApiClientBase
{
    public OpalineApiClient(HttpClient http, ILogger<OpalineApiClient> log) : base(http, log) { }

    public Task<ApiResult<List<ProdutoDto>>> GetProdutosAsync(CancellationToken ct = default)
        => SendAsync<List<ProdutoDto>>(HttpMethod.Get, "api/Produto", null, ct);

    public Task<ApiResult<ProdutoDto>> GetProdutoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<ProdutoDto>(HttpMethod.Get, $"api/Produto/{id}", null, ct);

    public Task<ApiResult<List<ProdutoDto>>> GetNovidadesAsync(int quantidade = 8, CancellationToken ct = default)
        => SendAsync<List<ProdutoDto>>(HttpMethod.Get, $"api/Produto/novidades?quantidade={quantidade}", null, ct);

    public Task<ApiResult<List<ProdutoDto>>> GetMaisVendidosAsync(int quantidade = 8, CancellationToken ct = default)
        => SendAsync<List<ProdutoDto>>(HttpMethod.Get, $"api/Produto/mais-vendidos?quantidade={quantidade}", null, ct);

    public Task<ApiResult<List<CategoriaDto>>> GetCategoriasAsync(CancellationToken ct = default)
        => SendAsync<List<CategoriaDto>>(HttpMethod.Get, "api/Categoria", null, ct);

    public Task<ApiResult<List<FreteOpcaoDto>>> GetFreteOpcoesAsync(CancellationToken ct = default)
        => SendAsync<List<FreteOpcaoDto>>(HttpMethod.Get, "api/frete/opcoes", null, ct);

    // Endereços
    public Task<ApiResult<List<EnderecoDto>>> GetEnderecosAsync(CancellationToken ct = default)
        => SendAsync<List<EnderecoDto>>(HttpMethod.Get, "api/enderecos", null, ct);

    public Task<ApiResult<EnderecoDto>> GetEnderecoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<EnderecoDto>(HttpMethod.Get, $"api/enderecos/{id}", null, ct);

    public Task<ApiResult<EnderecoDto>> CriarEnderecoAsync(EnderecoForm f, CancellationToken ct = default)
        => SendAsync<EnderecoDto>(HttpMethod.Post, "api/enderecos", f, ct);

    public Task<ApiResult<EnderecoDto>> EditarEnderecoAsync(Guid id, EnderecoForm f, CancellationToken ct = default)
        => SendAsync<EnderecoDto>(HttpMethod.Put, $"api/enderecos/{id}", f, ct);

    public Task<ApiResult<bool>> RemoverEnderecoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Delete, $"api/enderecos/{id}", null, ct);

    // Pedidos
    public Task<ApiResult<PedidoDto>> CriarPedidoAsync(CriarPedidoRequest req, CancellationToken ct = default)
        => SendAsync<PedidoDto>(HttpMethod.Post, "api/pedidos", req, ct);

    public Task<ApiResult<List<PedidoDto>>> GetPedidosAsync(CancellationToken ct = default)
        => SendAsync<List<PedidoDto>>(HttpMethod.Get, "api/pedidos", null, ct);

    public Task<ApiResult<PedidoDto>> GetPedidoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<PedidoDto>(HttpMethod.Get, $"api/pedidos/{id}", null, ct);

    public Task<ApiResult<PedidoDto>> CancelarPedidoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<PedidoDto>(HttpMethod.Post, $"api/pedidos/{id}/cancelar", null, ct);

    // ---- Administração (exige papel Admin; a API valida) ----
    public Task<ApiResult<ProdutoDto>> CriarProdutoAsync(ProdutoForm f, CancellationToken ct = default)
        => SendAsync<ProdutoDto>(HttpMethod.Post, "api/Produto", f, ct);

    public Task<ApiResult<ProdutoDto>> EditarProdutoAsync(Guid id, ProdutoForm f, CancellationToken ct = default)
        => SendAsync<ProdutoDto>(HttpMethod.Put, $"api/Produto/{id}", f, ct);

    public Task<ApiResult<bool>> RemoverProdutoAsync(Guid id, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Delete, $"api/Produto/{id}", null, ct);

    public Task<ApiResult<CategoriaDto>> CriarCategoriaAsync(CategoriaForm f, CancellationToken ct = default)
        => SendAsync<CategoriaDto>(HttpMethod.Post, "api/Categoria", f, ct);

    public Task<ApiResult<bool>> EditarCategoriaAsync(Guid id, CategoriaForm f, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Put, $"api/Categoria/{id}", new { id, f.Nome, f.Descricao }, ct);

    public Task<ApiResult<bool>> RemoverCategoriaAsync(Guid id, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Delete, $"api/Categoria/{id}", null, ct);

    public Task<ApiResult<List<FreteAdminDto>>> GetFreteAdminAsync(CancellationToken ct = default)
        => SendAsync<List<FreteAdminDto>>(HttpMethod.Get, "api/frete/admin", null, ct);

    public Task<ApiResult<FreteAdminDto>> GetFreteAdminAsync(Guid id, CancellationToken ct = default)
        => SendAsync<FreteAdminDto>(HttpMethod.Get, $"api/frete/admin/{id}", null, ct);

    public Task<ApiResult<FreteAdminDto>> CriarFreteAsync(FreteForm f, CancellationToken ct = default)
        => SendAsync<FreteAdminDto>(HttpMethod.Post, "api/frete/admin", f, ct);

    public Task<ApiResult<FreteAdminDto>> EditarFreteAsync(Guid id, FreteForm f, CancellationToken ct = default)
        => SendAsync<FreteAdminDto>(HttpMethod.Put, $"api/frete/admin/{id}", f, ct);

    public Task<ApiResult<bool>> RemoverFreteAsync(Guid id, CancellationToken ct = default)
        => SendAsync<bool>(HttpMethod.Delete, $"api/frete/admin/{id}", null, ct);

    public Task<ApiResult<List<PedidoDto>>> GetPedidosAdminAsync(CancellationToken ct = default)
        => SendAsync<List<PedidoDto>>(HttpMethod.Get, "api/pedidos/admin", null, ct);

    public Task<ApiResult<PedidoDto>> AtualizarStatusPedidoAsync(Guid id, string status, CancellationToken ct = default)
        => SendAsync<PedidoDto>(HttpMethod.Put, $"api/pedidos/{id}/status", new { status }, ct);

    public record ImagemUploadDto(string Url);

    public Task<ApiResult<ImagemUploadDto>> EnviarImagemProdutoAsync(Stream conteudo, string nomeArquivo, string contentType, CancellationToken ct = default)
    {
        var arquivo = new StreamContent(conteudo);
        arquivo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        var form = new MultipartFormDataContent { { arquivo, "arquivo", nomeArquivo } };
        return SendAsync<ImagemUploadDto>(HttpMethod.Post, "api/imagens/produto", form, ct);
    }
}
