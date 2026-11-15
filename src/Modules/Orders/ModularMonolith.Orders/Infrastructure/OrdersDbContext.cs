using Microsoft.EntityFrameworkCore;
using ModularMonolith.Orders.Domain;

namespace ModularMonolith.Orders.Infrastructure;

public class OrdersDbContext : DbContext
{
    public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var order = modelBuilder.Entity<Order>();
        order.ToTable("Orders_Orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(250);
        order.Property(o => o.TotalAmount).HasPrecision(18, 2);
        order.Property(o => o.Status).HasConversion<string>();

        order.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        var orderItem = modelBuilder.Entity<OrderItem>();
        orderItem.ToTable("Orders_OrderItems");
        orderItem.HasKey(i => i.Id);
        orderItem.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
        orderItem.Property(i => i.UnitPrice).HasPrecision(18, 2);
    }
}
