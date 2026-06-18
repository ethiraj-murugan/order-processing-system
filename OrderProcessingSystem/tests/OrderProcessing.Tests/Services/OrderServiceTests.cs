using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessing.API.Data;
using OrderProcessing.API.DTOs;
using OrderProcessing.API.Models;
using OrderProcessing.API.Services;
using Xunit;

namespace OrderProcessing.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _repositoryMock;
    private readonly Mock<ILogger<OrderService>> _loggerMock;
    private readonly IOrderService _sut;

    public OrderServiceTests()
    {
        _repositoryMock = new Mock<IOrderRepository>();
        _loggerMock = new Mock<ILogger<OrderService>>();
        _sut = new OrderService(_repositoryMock.Object, _loggerMock.Object);
    }

    // ── Create Order Tests ─────────────────────────────────────────────────

    [Fact]
    public async Task CreateOrder_ShouldReturnOrderResponse_WithCorrectTotalAmount()
    {
        // Arrange
        var request = CreateValidOrderRequest();
        _repositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => o);

        // Act
        var result = await _sut.CreateOrderAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.CustomerId, result.CustomerId);
        Assert.Equal(request.CustomerName, result.CustomerName);
        Assert.Equal("PENDING", result.Status);
        Assert.Equal(200m, result.TotalAmount); // 2 * 50 + 1 * 100 = 200
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task CreateOrder_ShouldCallRepository_Once()
    {
        // Arrange
        var request = CreateValidOrderRequest();
        _repositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => o);

        // Act
        await _sut.CreateOrderAsync(request);

        // Assert
        _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<Order>()), Times.Once);
    }

    // ── Get Order Tests ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetOrderById_ShouldReturnOrder_WhenOrderExists()
    {
        // Arrange
        var order = CreateSampleOrder();
        _repositoryMock
            .Setup(r => r.GetByIdAsync(order.Id))
            .ReturnsAsync(order);

        // Act
        var result = await _sut.GetOrderByIdAsync(order.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(order.Id, result.Id);
        Assert.Equal(order.CustomerName, result.CustomerName);
    }

    [Fact]
    public async Task GetOrderById_ShouldReturnNull_WhenOrderNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Order?)null);

        // Act
        var result = await _sut.GetOrderByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    // ── Cancel Order Tests ─────────────────────────────────────────────────

    [Fact]
    public async Task CancelOrder_ShouldSucceed_WhenOrderIsPending()
    {
        // Arrange
        var order = CreateSampleOrder(OrderStatus.PENDING);
        _repositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Order>())).ReturnsAsync((Order o) => o);

        // Act
        var result = await _sut.CancelOrderAsync(order.Id);

        // Assert
        Assert.Equal("CANCELLED", result.Status);
        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public async Task CancelOrder_ShouldThrowInvalidOperationException_WhenOrderIsNotPending()
    {
        // Arrange
        var order = CreateSampleOrder(OrderStatus.PROCESSING);
        _repositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.CancelOrderAsync(order.Id));
    }

    [Fact]
    public async Task CancelOrder_ShouldThrowKeyNotFoundException_WhenOrderNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Order?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.CancelOrderAsync(Guid.NewGuid()));
    }

    // ── Update Status Tests ─────────────────────────────────────────────────

    [Theory]
    [InlineData(OrderStatus.PENDING, "PROCESSING")]
    [InlineData(OrderStatus.PROCESSING, "SHIPPED")]
    [InlineData(OrderStatus.SHIPPED, "DELIVERED")]
    public async Task UpdateOrderStatus_ShouldSucceed_ForValidTransitions(
        OrderStatus currentStatus, string newStatus)
    {
        // Arrange
        var order = CreateSampleOrder(currentStatus);
        _repositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Order>())).ReturnsAsync((Order o) => o);

        // Act
        var result = await _sut.UpdateOrderStatusAsync(order.Id, newStatus);

        // Assert
        Assert.Equal(newStatus, result.Status);
    }

    [Fact]
    public async Task UpdateOrderStatus_ShouldThrow_ForInvalidTransition()
    {
        // Arrange — cannot go from DELIVERED back to PROCESSING
        var order = CreateSampleOrder(OrderStatus.DELIVERED);
        _repositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.UpdateOrderStatusAsync(order.Id, "PROCESSING"));
    }

    [Fact]
    public async Task GetAllOrders_ShouldReturnFilteredOrders_WhenStatusProvided()
    {
        // Arrange
        var orders = new List<Order>
        {
            CreateSampleOrder(OrderStatus.PENDING),
            CreateSampleOrder(OrderStatus.PROCESSING)
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync(OrderStatus.PENDING))
            .ReturnsAsync(orders.Where(o => o.Status == OrderStatus.PENDING));

        // Act
        var result = await _sut.GetAllOrdersAsync("PENDING");

        // Assert
        Assert.Single(result);
        Assert.All(result, o => Assert.Equal("PENDING", o.Status));
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static CreateOrderRequest CreateValidOrderRequest() => new()
    {
        CustomerId = "CUST-001",
        CustomerName = "Ethiraj Murugan",
        Items = new List<CreateOrderItemRequest>
        {
            new() { ProductId = "P1", ProductName = "Laptop", Quantity = 2, UnitPrice = 50m },
            new() { ProductId = "P2", ProductName = "Mouse", Quantity = 1, UnitPrice = 100m }
        }
    };

    private static Order CreateSampleOrder(OrderStatus status = OrderStatus.PENDING) => new()
    {
        Id = Guid.NewGuid(),
        CustomerId = "CUST-001",
        CustomerName = "Ethiraj Murugan",
        Status = status,
        TotalAmount = 200m,
        Items = new List<OrderItem>
        {
            new() { ProductId = "P1", ProductName = "Laptop", Quantity = 2, UnitPrice = 50m },
            new() { ProductId = "P2", ProductName = "Mouse", Quantity = 1, UnitPrice = 100m }
        }
    };
}
