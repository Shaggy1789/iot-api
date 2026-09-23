using System.Text.Json.Serialization;

namespace SIGMA_TI_API.Infrastructure.Configuration;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    [JsonPropertyName("SecretKey")]
    public string SecretKey { get; set; } = string.Empty;

    [JsonPropertyName("Issuer")]
    public string Issuer { get; set; } = string.Empty;

    [JsonPropertyName("Audience")]
    public string Audience { get; set; } = string.Empty;

    [JsonPropertyName("AccessTokenExpiryMinutes")]
    public int AccessTokenExpiryMinutes { get; set; } = 15;

    [JsonPropertyName("RefreshTokenExpiryMinutes")]
    public int RefreshTokenExpiryMinutes { get; set; } = 7 * 24 * 60; // 7 days
}
