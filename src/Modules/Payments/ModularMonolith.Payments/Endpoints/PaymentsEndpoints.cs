using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ModularMonolith.Payments.Application.Queries;

namespace ModularMonolith.Payments.Endpoints;

public static class PaymentsEndpoints
{
    public static void MapPaymentsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments").WithTags("Payments");

        group.MapGet("/", async (GetPaymentsQueries queries) =>
        {
            var payments = await queries.GetAllAsync();
            return Results.Ok(payments);
        })
        .WithName("GetAllPayments")
        .WithSummary("List all recorded payment transactions");

        group.MapGet("/{id:guid}", async (Guid id, GetPaymentsQueries queries) =>
        {
            var payment = await queries.GetByIdAsync(id);
            if (payment is null)
                return Results.NotFound(new { message = $"Payment '{id}' was not found." });

            return Results.Ok(payment);
        })
        .WithName("GetPaymentById")
        .WithSummary("Get payment by ID");
    }
}
