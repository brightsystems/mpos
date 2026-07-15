using MposApi.Application.Abstractions.Persistence;
using MposApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MposApi.Infrastructure.Persistence.Repositories;

public sealed class TaxRepository(AppDbContext dbContext) : ITaxRepository
{
    public Task<TaxDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.TaxDefinitions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TaxDefinition>> GetByOrganizationAsync(
        Guid organizationId,
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TaxDefinitions.Where(x => x.OrganizationId == organizationId);

        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<TaxDefinition?> GetByOrganizationAndCodeAsync(
        Guid organizationId,
        string code,
        CancellationToken cancellationToken = default) =>
        dbContext.TaxDefinitions.FirstOrDefaultAsync(
            x => x.OrganizationId == organizationId && x.Code == code,
            cancellationToken);

    public async Task<IReadOnlyList<TaxDefinition>> GetByIdsAsync(
        Guid organizationId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.TaxDefinitions
            .Where(x => x.OrganizationId == organizationId && ids.Contains(x.Id) && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(TaxDefinition tax, CancellationToken cancellationToken = default)
    {
        dbContext.TaxDefinitions.Add(tax);
        return Task.CompletedTask;
    }

    public Task AddRangeAsync(IEnumerable<TaxDefinition> taxes, CancellationToken cancellationToken = default)
    {
        dbContext.TaxDefinitions.AddRange(taxes);
        return Task.CompletedTask;
    }

    public Task<bool> IsAssignedToAnyItemAsync(Guid taxDefinitionId, CancellationToken cancellationToken = default) =>
        dbContext.MenuItemTaxes.AnyAsync(x => x.TaxDefinitionId == taxDefinitionId, cancellationToken);
}
