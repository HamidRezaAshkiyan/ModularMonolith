using Microsoft.EntityFrameworkCore;
using ModularMonolith.Payments.Contracts.DTOs;
using ModularMonolith.Payments.Infrastructure;

namespace ModularMonolith.Payments.Application.Queries;

public class GetPaymentsQueries
{
    private readonly PaymentsDbContext _dbContext;

    public GetPaymentsQueries(PaymentsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PaymentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var payments = await _dbContext.Payments
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return payments.Select(p => new PaymentDto(
            p.Id,
            p.OrderId,
            p.Amount,
            p.Status.ToString(),
            p.TransactionReference,
            p.CreatedAtUtc
        )).ToList();
    }

    public async Task<PaymentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var p = await _dbContext.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (p == null) return null;

        return new PaymentDto(
            p.Id,
            p.OrderId,
            p.Amount,
            p.Status.ToString(),
            p.TransactionReference,
            p.CreatedAtUtc
        );
    }
}
