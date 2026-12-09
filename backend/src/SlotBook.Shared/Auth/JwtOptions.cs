namespace SlotBook.Shared.Auth;

/// <summary>Налаштування JWT. Секція "Jwt" в appsettings або змінні середовища Jwt__Key тощо.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "slotbook";
    public string Audience { get; set; } = "slotbook-clients";

    /// <summary>Симетричний ключ підпису (HS256), мінімум 32 символи.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 120;
}
