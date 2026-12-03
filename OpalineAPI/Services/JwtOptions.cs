namespace OpalineAPI.Services;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "OpalineAPI";
    public string Audience { get; set; } = "OpalineClient";
    /// <summary>Chave de assinatura (HMAC-SHA256). Mínimo 32 caracteres. NUNCA versionar: usar user-secrets / variável de ambiente Jwt__Key.</summary>
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
}
