using Microsoft.EntityFrameworkCore;
using ModularMonolith.Payments.Domain;

namespace ModularMonolith.Payments.Infrastructure;

public class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var payment = modelBuilder.Entity<Payment>();
        payment.ToTable("Payments_Payments");
        payment.HasKey(p => p.Id);
        payment.Property(p => p.Amount).HasPrecision(18, 2);
        payment.Property(p => p.Status).HasConversion<string>();
        payment.Property(p => p.TransactionReference).HasMaxLength(100);
        payment.Property(p => p.FailureReason).HasMaxLength(500);
    }
}
