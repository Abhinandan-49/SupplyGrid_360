namespace SupplyGrid360.Application.DTOs;

public sealed record SupplierDto(
    Guid Id,
    string Name,
    string ContactEmail,
    int LeadTimeDays,
    bool IsActive);

public sealed record CreateSupplierRequest(
    string Name,
    string ContactEmail,
    int LeadTimeDays,
    bool IsActive = true);
