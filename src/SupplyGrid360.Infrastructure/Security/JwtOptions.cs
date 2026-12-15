namespace SupplyGrid360.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SupplyGrid360";
    public string Audience { get; set; } = "SupplyGrid360.Clients";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
}
