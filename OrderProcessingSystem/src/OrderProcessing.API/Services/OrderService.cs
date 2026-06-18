using OrderProcessing.API.Data;
using OrderProcessing.API.DTOs;
using OrderProcessing.API.Models;

namespace OrderProcessing.API.Services;

public interface IOrderService
{
    Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request);
    Task<OrderResponse?> GetOrderByIdAsync(Guid id);
    Task<IEnumerable<OrderResponse>> GetAllOrdersAsync(string? status = null);
    Task<OrderResponse> UpdateOrderStatusAsync(Guid id, string newStatus);
    Task<OrderResponse> CancelOrderAsync(Guid id);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IOrderRepository repository, ILogger<OrderService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request)
    {
        _logger.LogInformation("Creating order for customer {CustomerId}", request.CustomerId);

        var order = new Order
        {
            CustomerId = request.CustomerId,
            CustomerName = request.CustomerName,
            Status = OrderStatus.PENDING,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        // Calculate total
        order.TotalAmount = order.Items.Sum(i => i.SubTotal);

        var created = await _repository.CreateAsync(order);

        _logger.LogInformation("Order {OrderId} created successfully with total {Total}",
            created.Id, created.TotalAmount);

        return MapToResponse(created);
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(Guid id)
    {
        var order = await _repository.GetByIdAsync(id);
        return order == null ? null : MapToResponse(order);
    }

    public async Task<IEnumerable<OrderResponse>> GetAllOrdersAsync(string? status = null)
    {
        OrderStatus? statusFilter = null;

        if (!string.IsNullOrEmpty(status))
        {
            if (!Enum.TryParse<OrderStatus>(status.ToUpper(), out var parsedStatus))
                throw new ArgumentException($"Invalid status: {status}. Valid values: PENDING, PROCESSING, SHIPPED, DELIVERED, CANCELLED");

            statusFilter = parsedStatus;
        }

        var orders = await _repository.GetAllAsync(statusFilter);
        return orders.Select(MapToResponse);
    }

    public async Task<OrderResponse> UpdateOrderStatusAsync(Guid id, string newStatus)
    {
        var order = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Order {id} not found");

        if (!Enum.TryParse<OrderStatus>(newStatus.ToUpper(), out var parsedStatus))
            throw new ArgumentException($"Invalid status: {newStatus}");

        // Validate status transition
        ValidateStatusTransition(order.Status, parsedStatus);

        order.Status = parsedStatus;
        var updated = await _repository.UpdateAsync(order);

        _logger.LogInformation("Order {OrderId} status updated to {Status}", id, parsedStatus);

        return MapToResponse(updated);
    }

    public async Task<OrderResponse> CancelOrderAsync(Guid id)
    {
        var order = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Order {id} not found");

        if (order.Status != OrderStatus.PENDING)
            throw new InvalidOperationException(
                $"Cannot cancel order in {order.Status} status. Only PENDING orders can be cancelled.");

        order.Status = OrderStatus.CANCELLED;
        var updated = await _repository.UpdateAsync(order);

        _logger.LogInformation("Order {OrderId} cancelled successfully", id);

        return MapToResponse(updated);
    }

    private static void ValidateStatusTransition(OrderStatus current, OrderStatus next)
    {
        // Define valid transitions
        var validTransitions = new Dictionary<OrderStatus, List<OrderStatus>>
        {
            [OrderStatus.PENDING] = new() { OrderStatus.PROCESSING, OrderStatus.CANCELLED },
            [OrderStatus.PROCESSING] = new() { OrderStatus.SHIPPED },
            [OrderStatus.SHIPPED] = new() { OrderStatus.DELIVERED },
            [OrderStatus.DELIVERED] = new(),
            [OrderStatus.CANCELLED] = new()
        };

        if (!validTransitions[current].Contains(next))
            throw new InvalidOperationException(
                $"Invalid status transition from {current} to {next}. " +
                $"Valid transitions: {string.Join(", ", validTransitions[current])}");
    }

    private static OrderResponse MapToResponse(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        CustomerName = order.CustomerName,
        Status = order.Status.ToString(),
        TotalAmount = order.TotalAmount,
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        Items = order.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            SubTotal = i.SubTotal
        }).ToList()
    };
}
