using Microsoft.EntityFrameworkCore;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Catalog.Contracts.DTOs;
using ModularMonolith.Catalog.Infrastructure;

namespace ModularMonolith.Catalog.Application;

/// <summary>
/// Implements the public ICatalogModule contract.
/// Allows Orders (and other modules) to perform synchronous queries against Catalog
/// without knowing about CatalogDbContext or internal domain entities.
/// </summary>
public class CatalogModuleApi : ICatalogModule
{
    private readonly CatalogDbContext _dbContext;

    public CatalogModuleApi(CatalogDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ProductDto?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        return product is null
            ? null
            : new ProductDto(product.Id, product.Name, product.Description, product.Price, product.StockQuantity);
    }

    public async Task<bool> HasSufficientStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        return product != null && product.HasStock(quantity);
    }

    public async Task<IReadOnlyList<ProductDto>> GetProductsByIdsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToList();
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(cancellationToken);

        return products
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price, p.StockQuantity))
            .ToList();
    }
}
