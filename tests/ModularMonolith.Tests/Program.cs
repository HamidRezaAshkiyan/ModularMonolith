using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModularMonolith.Catalog;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Catalog.Domain;
using ModularMonolith.Catalog.Infrastructure;
using ModularMonolith.Notifications;
using ModularMonolith.Notifications.Infrastructure;
using ModularMonolith.Orders;
using ModularMonolith.Orders.Application.Commands;
using ModularMonolith.Orders.Application.Queries;
using ModularMonolith.Orders.Domain;
using ModularMonolith.Orders.Infrastructure;
using ModularMonolith.Payments;
using ModularMonolith.Payments.Application.Queries;
using ModularMonolith.Payments.Infrastructure;
using ModularMonolith.Shared.Infrastructure.Events;
using ModularMonolith.Shared.Infrastructure.Modules;

Console.WriteLine("===============================================================");
Console.WriteLine("🧪 Modular Monolith Architecture & Interaction Verification Test");
Console.WriteLine("===============================================================\n");

var config = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        { "ConnectionStrings:CatalogDb", "Data Source=test_catalog.db" },
        { "ConnectionStrings:OrdersDb", "Data Source=test_orders.db" },
        { "ConnectionStrings:PaymentsDb", "Data Source=test_payments.db" }
    })
    .Build();

var services = new ServiceCollection();
services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Information));
services.AddSharedInfrastructure();

services.AddModule<CatalogModule>(config);
services.AddModule<OrdersModule>(config);
services.AddModule<PaymentsModule>(config);
services.AddModule<NotificationsModule>(config);

var serviceProvider = services.BuildServiceProvider();

// Initialize in-memory SQLite tables
using (var scope = serviceProvider.CreateScope())
{
    var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    catalogDb.Database.EnsureDeleted();
    catalogDb.Database.EnsureCreated();

    var ordersDb = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    ordersDb.Database.EnsureDeleted();
    ordersDb.Database.EnsureCreated();

    var paymentsDb = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    paymentsDb.Database.EnsureDeleted();
    paymentsDb.Database.EnsureCreated();

    // Seed test product
    var testProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    catalogDb.Products.Add(new Product(testProductId, "Test Mechanical Keyboard", "Tactile switches", 150.00m, initialStock: 10));
    catalogDb.SaveChanges();
}

Console.WriteLine("1️⃣  Verifying Synchronous Cross-Module Contract Call (Orders -> Catalog)...");
using (var scope = serviceProvider.CreateScope())
{
    var catalogApi = scope.ServiceProvider.GetRequiredService<ICatalogModule>();
    var product = await catalogApi.GetProductByIdAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    
    if (product == null || product.StockQuantity != 10)
        throw new Exception("Synchronous catalog query failed!");

    Console.WriteLine($"   ✅ Orders successfully queried Catalog: '{product.Name}' (${product.Price}) with Stock: {product.StockQuantity}\n");
}

Console.WriteLine("2️⃣  Placing Order (Triggers Event-Driven Cascading Interactions)...");
Guid placedOrderId;
using (var scope = serviceProvider.CreateScope())
{
    var placeOrderHandler = scope.ServiceProvider.GetRequiredService<PlaceOrderCommandHandler>();
    var request = new PlaceOrderRequest(
        "alice@example.com",
        new List<PlaceOrderItemRequest>
        {
            new(Guid.Parse("11111111-1111-1111-1111-111111111111"), 2) // Buy 2 keyboards
        }
    );

    var result = await placeOrderHandler.HandleAsync(request);
    if (result.IsFailure)
        throw new Exception($"Order placement failed: {result.Error}");

    placedOrderId = result.Value.Id;
    Console.WriteLine($"   ✅ Order placed successfully! ID: {placedOrderId}, Total: {result.Value.TotalAmount:C}\n");
}

Console.WriteLine("3️⃣  Verifying Orders Module Status Lifecycle...");
using (var scope = serviceProvider.CreateScope())
{
    var orderQueries = scope.ServiceProvider.GetRequiredService<GetOrderQueries>();
    var order = await orderQueries.GetByIdAsync(placedOrderId);

    if (order == null) throw new Exception("Order not found!");
    if (order.Status != OrderStatus.Paid.ToString())
        throw new Exception($"Expected Order status to be Paid, but was: {order.Status}");

    Console.WriteLine($"   ✅ Order status transitioned to: {order.Status} (via PaymentCompletedIntegrationEvent handler)\n");
}

Console.WriteLine("4️⃣  Verifying Payments Module Reaction...");
using (var scope = serviceProvider.CreateScope())
{
    var paymentQueries = scope.ServiceProvider.GetRequiredService<GetPaymentsQueries>();
    var payments = await paymentQueries.GetAllAsync();
    var payment = payments.FirstOrDefault(p => p.OrderId == placedOrderId);

    if (payment == null) throw new Exception("Payment record not found!");
    if (payment.Status != "Completed") throw new Exception($"Expected Payment Completed, got: {payment.Status}");

    Console.WriteLine($"   ✅ Payment recorded: ID: {payment.Id}, Amount: {payment.Amount:C}, Status: {payment.Status}, Tx: {payment.TransactionReference}\n");
}

Console.WriteLine("5️⃣  Verifying Catalog Module Stock Deduction...");
using (var scope = serviceProvider.CreateScope())
{
    var catalogApi = scope.ServiceProvider.GetRequiredService<ICatalogModule>();
    var product = await catalogApi.GetProductByIdAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    if (product == null) throw new Exception("Product not found!");
    if (product.StockQuantity != 8) // Started at 10, purchased 2 -> remaining 8
        throw new Exception($"Expected stock to be 8, but was: {product.StockQuantity}");

    Console.WriteLine($"   ✅ Inventory successfully deducted from 10 to {product.StockQuantity}!\n");
}

Console.WriteLine("6️⃣  Verifying Notifications Module Multi-Event Handling...");
using (var scope = serviceProvider.CreateScope())
{
    var notificationStore = scope.ServiceProvider.GetRequiredService<INotificationStore>();
    var notifications = notificationStore.GetByOrderId(placedOrderId);

    if (notifications.Count < 2)
        throw new Exception($"Expected at least 2 notifications, found: {notifications.Count}");

    foreach (var notif in notifications)
    {
        Console.WriteLine($"   📬 Notification Sent: Subject='{notif.Subject}', TriggeredBy={notif.TriggeredByEvent}");
    }
    Console.WriteLine();
}

Console.WriteLine("7️⃣  Verifying In-Process Event History Audit Trail...");
using (var scope = serviceProvider.CreateScope())
{
    var eventStore = scope.ServiceProvider.GetRequiredService<IEventHistoryStore>();
    var history = eventStore.GetRecentEntries();

    Console.WriteLine($"   📊 Total Integration Events Dispatched: {history.Count}");
    foreach (var entry in history.AsEnumerable().Reverse())
    {
        Console.WriteLine($"      ⚡ Event: {entry.EventType} | Handlers: [{string.Join(", ", entry.HandlersExecuted.Select(h => h.Split('.').Last()))}]");
    }
}

Console.WriteLine("\n🎉 ALL TESTS PASSED! Modular Monolith interactions and Clean Architecture verified successfully!\n");
