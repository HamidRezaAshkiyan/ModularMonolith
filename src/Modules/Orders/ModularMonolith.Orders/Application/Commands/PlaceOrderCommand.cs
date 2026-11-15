using Microsoft.Extensions.Logging;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Orders.Contracts.DTOs;
using ModularMonolith.Orders.Contracts.Events;
using ModularMonolith.Orders.Domain;
using ModularMonolith.Orders.Infrastructure;
using ModularMonolith.Shared.Kernel.Common;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Orders.Application.Commands;

public record PlaceOrderItemRequest(Guid ProductId, int Quantity);
public record PlaceOrderRequest(string CustomerEmail, List<PlaceOrderItemRequest> Items);

public class PlaceOrderCommandHandler
{
    private readonly OrdersDbContext _dbContext;
    private readonly ICatalogModule _catalogModule;
    private readonly IEventBus _eventBus;
    private readonly ILogger<PlaceOrderCommandHandler> _logger;

    public PlaceOrderCommandHandler(
        OrdersDbContext dbContext,
        ICatalogModule catalogModule,
        IEventBus eventBus,
        ILogger<PlaceOrderCommandHandler> logger)
    {
        _dbContext = dbContext;
        _catalogModule = catalogModule;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> HandleAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerEmail))
            return Result<OrderDto>.Failure("Customer email is required.");

        if (request.Items == null || !request.Items.Any())
            return Result<OrderDto>.Failure("At least one item is required to place an order.");

        var orderId = Guid.NewGuid();
        var orderItems = new List<OrderItem>();
        var integrationItems = new List<OrderItemPlaced>();

        // Synchronous Module Interaction:
        // Query the Catalog module via its public ICatalogModule contract interface
        foreach (var reqItem in request.Items)
        {
            var product = await _catalogModule.GetProductByIdAsync(reqItem.ProductId, cancellationToken);
            if (product == null)
            {
                return Result<OrderDto>.Failure($"Product with ID '{reqItem.ProductId}' does not exist in catalog.");
            }

            if (product.StockQuantity < reqItem.Quantity)
            {
                return Result<OrderDto>.Failure($"Insufficient stock for '{product.Name}'. Available: {product.StockQuantity}, Requested: {reqItem.Quantity}.");
            }

            var item = new OrderItem(
                Guid.NewGuid(),
                orderId,
                product.Id,
                product.Name,
                reqItem.Quantity,
                product.Price
            );

            orderItems.Add(item);
            integrationItems.Add(new OrderItemPlaced(product.Id, product.Name, reqItem.Quantity, product.Price));
        }

        var order = new Order(orderId, request.CustomerEmail, orderItems);
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("🛒 [Orders Module] Order '{OrderId}' created in PendingPayment status. Total: {Total:C}",
            order.Id, order.TotalAmount);

        // Asynchronous Module Interaction:
        // Publish integration event to announce the order was placed
        await _eventBus.PublishAsync(new OrderPlacedIntegrationEvent(
            order.Id,
            order.CustomerEmail,
            order.TotalAmount,
            integrationItems
        ), cancellationToken);

        var dto = new OrderDto(
            order.Id,
            order.CustomerEmail,
            order.Status.ToString(),
            order.TotalAmount,
            order.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
            order.CreatedAtUtc
        );

        return Result<OrderDto>.Success(dto);
    }
}
