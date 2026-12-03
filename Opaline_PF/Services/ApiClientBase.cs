using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Opaline_PF.Services;

/// <summary>Envio HTTP padronizado: JSON, tratamento de erro, mensagens em pt-BR e extração das mensagens devolvidas pela API.</summary>
public abstract class ApiClientBase
{
    private const string MsgIndisponivel = "Não foi possível conectar ao servidor da loja. Tente novamente em instantes.";
    protected readonly HttpClient Http;
    protected readonly ILogger Log;

    protected ApiClientBase(HttpClient http, ILogger log)
    {
        Http = http;
        Log = log;
    }

    protected async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is HttpContent conteudo) request.Content = conteudo;
            else if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

            using var response = await Http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                if (typeof(T) == typeof(bool)) return ApiResult<T>.Ok((T)(object)true, response.StatusCode);
                var data = await response.Content.ReadFromJsonAsync<T>(ct);
                return data is null
                    ? ApiResult<T>.Fail("Resposta vazia do servidor.", response.StatusCode)
                    : ApiResult<T>.Ok(data, response.StatusCode);
            }

            var raw = await response.Content.ReadAsStringAsync(ct);
            var mensagens = ExtrairMensagens(raw);
            Log.LogWarning("API {Method} {Url} respondeu {Status}", method, url, (int)response.StatusCode);

            var padrao = response.StatusCode switch
            {
                HttpStatusCode.NotFound => "Registro não encontrado.",
                HttpStatusCode.BadRequest => "Os dados enviados são inválidos.",
                HttpStatusCode.Unauthorized => "Sua sessão expirou. Entre novamente.",
                HttpStatusCode.Forbidden => "Você não tem permissão para esta ação.",
                HttpStatusCode.Conflict => "A operação não pôde ser concluída por conflito de dados.",
                HttpStatusCode.Locked => "Muitas tentativas incorretas. Tente novamente em alguns minutos.",
                _ => "O servidor não conseguiu concluir a operação. Tente novamente em instantes."
            };
            var lista = mensagens.Count > 0 ? mensagens : new List<string> { padrao };
            return ApiResult<T>.Fail(string.Join(" ", lista), response.StatusCode, lista);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException
                                   || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            Log.LogError(ex, "Falha ao chamar a API: {Method} {Url}", method, url);
            return ApiResult<T>.Fail(MsgIndisponivel);
        }
    }

    /// <summary>Lê { erro }, { erros: [] } e ProblemDetails/ValidationProblemDetails ({ errors: { campo: [..] } }).</summary>
    private static List<string> ExtrairMensagens(string raw)
    {
        var lista = new List<string>();
        if (string.IsNullOrWhiteSpace(raw)) return lista;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return lista;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.NameEquals("erro") && prop.Value.ValueKind == JsonValueKind.String)
                    lista.Add(prop.Value.GetString()!);
                else if (prop.NameEquals("erros") && prop.Value.ValueKind == JsonValueKind.Array)
                    lista.AddRange(prop.Value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!));
                else if (prop.NameEquals("errors") && prop.Value.ValueKind == JsonValueKind.Object)
                    foreach (var campo in prop.Value.EnumerateObject())
                        if (campo.Value.ValueKind == JsonValueKind.Array)
                            lista.AddRange(campo.Value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!));
            }
        }
        catch (JsonException) { /* corpo não-JSON: usa mensagem padrão */ }
        return lista.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
    }
}
