namespace Server.Services;

/// <summary>
/// Настройки JWT, читаются из секции "Jwt" в appsettings.
/// ВАЖНО: ключ <see cref="Key"/> в продакшене должен браться из секретов
/// (User Secrets / переменные окружения / Key Vault), а не из appsettings.json.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 120;
}
