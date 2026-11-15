namespace ModularMonolith.Catalog.Contracts.DTOs;

public record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity
);
