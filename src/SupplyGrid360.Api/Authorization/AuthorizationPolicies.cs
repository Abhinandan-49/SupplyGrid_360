using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Api.Authorization;

public static class AuthorizationPolicies
{
    public const string ReadAccess = "ReadAccess";
    public const string OperationsAccess = "OperationsAccess";
    public const string AdminOnly = "AdminOnly";

    public static readonly string[] AllRoles =
    [
        nameof(UserRole.Admin),
        nameof(UserRole.WarehouseManager),
        nameof(UserRole.Viewer)
    ];

    public static readonly string[] OperationsRoles =
    [
        nameof(UserRole.Admin),
        nameof(UserRole.WarehouseManager)
    ];
}
