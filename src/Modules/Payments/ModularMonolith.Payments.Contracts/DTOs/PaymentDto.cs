namespace ModularMonolith.Payments.Contracts.DTOs;

public record PaymentDto(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    string Status,
    string? TransactionReference,
    DateTime CreatedAtUtc
);
