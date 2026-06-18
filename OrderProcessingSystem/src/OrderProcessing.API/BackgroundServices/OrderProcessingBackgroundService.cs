using OrderProcessing.API.Data;
using OrderProcessing.API.Models;

namespace OrderProcessing.API.BackgroundServices;

/// <summary>
/// Background job that automatically moves PENDING orders to PROCESSING every 5 minutes.
/// Uses IHostedService with a periodic timer — production-grade approach at EY for Azure Durable Functions.
/// </summary>
public class OrderProcessingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderProcessingBackgroundService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(5);

    public OrderProcessingBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<OrderProcessingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Order Processing Background Service started. " +
            "Will process PENDING orders every {Interval} minutes", _interval.TotalMinutes);

        // Use PeriodicTimer for .NET 6+ — more efficient than Task.Delay loops
        using var timer = new PeriodicTimer(_interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingOrdersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing pending orders");
            }

            // Wait for next tick
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    private async Task ProcessPendingOrdersAsync(CancellationToken cancellationToken)
    {
        // Create a new scope to resolve scoped services (IOrderRepository)
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

        var pendingOrders = await repository.GetByStatusAsync(OrderStatus.PENDING);
        var ordersList = pendingOrders.ToList();

        if (!ordersList.Any())
        {
            _logger.LogDebug("No PENDING orders found to process");
            return;
        }

        _logger.LogInformation("Found {Count} PENDING orders to process", ordersList.Count);

        var processedCount = 0;

        foreach (var order in ordersList)
        {
            if (cancellationToken.IsCancellationRequested) break;

            order.Status = OrderStatus.PROCESSING;
            await repository.UpdateAsync(order);
            processedCount++;

            _logger.LogInformation("Order {OrderId} automatically moved from PENDING to PROCESSING",
                order.Id);
        }

        _logger.LogInformation("Background job completed. Processed {Count} orders", processedCount);
    }
}
