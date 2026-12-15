using Microsoft.AspNetCore.Http.HttpResults;
using SupplyGrid360.Api.Authorization;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Api.Endpoints;

public static class AlertEndpoints
{
    public static IEndpointRouteBuilder MapAlertEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/alerts")
            .WithTags("Reorder Alerts")
            .RequireAuthorization(AuthorizationPolicies.ReadAccess);

        group.MapGet("/", GetAlerts)
            .WithName("GetReorderAlerts")
            .WithSummary("List active reorder alerts, optionally filtered by warehouse.")
            .Produces<PagedResult<ReorderAlertDto>>(StatusCodes.Status200OK);

        group.MapPatch("/{id:guid}/acknowledge", AcknowledgeAlert)
            .RequireAuthorization(AuthorizationPolicies.OperationsAccess)
            .WithName("AcknowledgeReorderAlert")
            .WithSummary("Acknowledge an active reorder alert.")
            .Produces<ReorderAlertDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Ok<PagedResult<ReorderAlertDto>>> GetAlerts(
        IAlertService alertService,
        Guid? warehouseId = null,
        ReorderAlertStatus? status = null,
        bool includeResolved = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await alertService.GetAlertsAsync(
            new AlertQuery(warehouseId, status, includeResolved, page, pageSize),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<ReorderAlertDto>> AcknowledgeAlert(
        Guid id,
        IAlertService alertService,
        CancellationToken cancellationToken)
    {
        var updated = await alertService.AcknowledgeAsync(id, cancellationToken);
        return TypedResults.Ok(updated);
    }
}
