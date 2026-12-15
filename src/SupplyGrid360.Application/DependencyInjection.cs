using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SupplyGrid360.Application.Services;

namespace SupplyGrid360.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<ILowStockMonitorService, LowStockMonitorService>();

        return services;
    }
}
