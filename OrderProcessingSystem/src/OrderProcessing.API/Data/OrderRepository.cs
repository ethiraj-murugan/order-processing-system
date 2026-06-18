using OrderProcessing.API.Models;
using System.Collections.Concurrent;

namespace OrderProcessing.API.Data;

/// <summary>
/// Thread-safe in-memory data store using ConcurrentDictionary.
/// In production, this would be replaced with Entity Framework Core + SQL Server/PostgreSQL.
/// </summary>
public interface IOrderRepository
{
    Task<Order> CreateAsync(Order order);
    Task<Order?> GetByIdAsync(Guid id);
    Task<IEnumerable<Order>> GetAllAsync(OrderStatus? statusFilter = null);
    Task<Order> UpdateAsync(Order order);
    Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status);
}

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public Task<Order> CreateAsync(Order order)
    {
        _orders[order.Id] = order;
        return Task.FromResult(order);
    }

    public Task<Order?> GetByIdAsync(Guid id)
    {
        _orders.TryGetValue(id, out var order);
        return Task.FromResult(order);
    }

    public Task<IEnumerable<Order>> GetAllAsync(OrderStatus? statusFilter = null)
    {
        var orders = _orders.Values.AsEnumerable();

        if (statusFilter.HasValue)
            orders = orders.Where(o => o.Status == statusFilter.Value);

        return Task.FromResult(orders.OrderByDescending(o => o.CreatedAt));
    }

    public Task<Order> UpdateAsync(Order order)
    {
        order.UpdatedAt = DateTime.UtcNow;
        _orders[order.Id] = order;
        return Task.FromResult(order);
    }

    public Task<IEnumerable<Order>> GetByStatusAsync(OrderStatus status)
    {
        var orders = _orders.Values
            .Where(o => o.Status == status)
            .AsEnumerable();
        return Task.FromResult(orders);
    }
}
