using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SupplyGrid360.Application.Services;

namespace SupplyGrid360.Infrastructure.BackgroundServices;

public sealed class LowStockMonitorWorker : BackgroundService
{
    private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LowStockMonitorWorker> _logger;

    public LowStockMonitorWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<LowStockMonitorWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("LowStockMonitorWorker started with {IntervalSeconds}s scan interval.", ScanInterval.TotalSeconds);

        await RunScanSafelyAsync(stoppingToken);

        using var timer = new PeriodicTimer(ScanInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunScanSafelyAsync(stoppingToken);
        }
    }

    private async Task RunScanSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var monitorService = scope.ServiceProvider.GetRequiredService<ILowStockMonitorService>();
            var created = await monitorService.ScanAndCreateAlertsAsync(stoppingToken);

            if (created > 0)
            {
                _logger.LogInformation("LowStockMonitorWorker generated {AlertCount} new reorder alerts.", created);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "LowStockMonitorWorker encountered an error while scanning stock thresholds.");
        }
    }
}
