using MposApi.Domain.Entities;

namespace MposApi.Application.Abstractions.Persistence;

public interface ITaxRepository
{
    Task<TaxDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaxDefinition>> GetByOrganizationAsync(Guid organizationId, bool activeOnly = false, CancellationToken cancellationToken = default);

    Task<TaxDefinition?> GetByOrganizationAndCodeAsync(Guid organizationId, string code, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaxDefinition>> GetByIdsAsync(Guid organizationId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

    Task AddAsync(TaxDefinition tax, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<TaxDefinition> taxes, CancellationToken cancellationToken = default);

    Task<bool> IsAssignedToAnyItemAsync(Guid taxDefinitionId, CancellationToken cancellationToken = default);
}
