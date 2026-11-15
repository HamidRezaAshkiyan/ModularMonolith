using ModularMonolith.Catalog.Contracts.DTOs;

namespace ModularMonolith.Catalog.Contracts;

/// <summary>
/// Public interface exposed by the Catalog Module for synchronous in-process queries.
/// Other modules (like Orders) depend ONLY on this contract interface, not on Catalog internals or DbContext.
/// </summary>
public interface ICatalogModule
{
    Task<ProductDto?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<bool> HasSufficientStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductDto>> GetProductsByIdsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);
}
