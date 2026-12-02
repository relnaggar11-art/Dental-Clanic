namespace DentalClinic.Infrastructure.Identity;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "DentalClinic.API";
    public string Audience { get; set; } = "DentalClinic.Client";
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 20;
    public int RefreshTokenDays { get; set; } = 7;
}

public sealed class SeedAdminSettings
{
    public const string SectionName = "SeedAdmin";

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class StorageSettings
{
    public const string SectionName = "Storage";

    public string UploadsRootPath { get; set; } = "App_Data/SecureUploads";
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
}
