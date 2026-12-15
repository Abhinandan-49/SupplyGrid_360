using SupplyGrid360.Domain.Entities;

namespace SupplyGrid360.Application.Abstractions;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(AppUser user);
}
