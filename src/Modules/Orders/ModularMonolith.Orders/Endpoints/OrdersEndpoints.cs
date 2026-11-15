using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ModularMonolith.Orders.Application.Commands;
using ModularMonolith.Orders.Application.Queries;

namespace ModularMonolith.Orders.Endpoints;

public static class OrdersEndpoints
{
    public static void MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapPost("/", async (PlaceOrderRequest request, PlaceOrderCommandHandler handler) =>
        {
            var result = await handler.HandleAsync(request);
            if (result.IsFailure)
            {
                return Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/orders/{result.Value.Id}", result.Value);
        })
        .WithName("PlaceOrder")
        .WithSummary("Place a new order (triggers cross-module integration events)");

        group.MapGet("/", async (GetOrderQueries queries) =>
        {
            var orders = await queries.GetAllAsync();
            return Results.Ok(orders);
        })
        .WithName("GetAllOrders")
        .WithSummary("Get all orders");

        group.MapGet("/{id:guid}", async (Guid id, GetOrderQueries queries) =>
        {
            var order = await queries.GetByIdAsync(id);
            if (order is null)
                return Results.NotFound(new { message = $"Order '{id}' was not found." });

            return Results.Ok(order);
        })
        .WithName("GetOrderById")
        .WithSummary("Get order by ID");
    }
}
