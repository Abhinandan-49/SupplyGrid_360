namespace SupplyGrid360.Application.DTOs;

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    string Email,
    string FullName,
    string Role);
