using MposApi.Domain.Entities;

namespace MposApi.Application.Abstractions.Persistence;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Payment?> GetByChapaTxRefAsync(string txRef, CancellationToken cancellationToken = default);

    Task<Payment?> GetByTelebirrOutTradeNoAsync(string outTradeNo, CancellationToken cancellationToken = default);

    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
}

public interface IFiscalInvoiceRepository
{
    Task<FiscalInvoice?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<FiscalInvoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(FiscalInvoice invoice, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FiscalInvoice>> GetPendingRetriesAsync(int maxCount, CancellationToken cancellationToken = default);
}

public interface ISettlementRepository
{
    Task AddAsync(PaymentSettlement settlement, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentSettlement>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}

public interface IMorSettingsRepository
{
    Task<OrganizationMorSettings?> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task AddAsync(OrganizationMorSettings settings, CancellationToken cancellationToken = default);
}

public interface IPaymentSettingsRepository
{
    Task<OrganizationPaymentSettings?> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task AddAsync(OrganizationPaymentSettings settings, CancellationToken cancellationToken = default);
}

public interface IChapaWebhookRepository
{
    Task<ChapaWebhookEvent?> GetByEventIdAsync(string eventId, CancellationToken cancellationToken = default);

    Task AddAsync(ChapaWebhookEvent webhookEvent, CancellationToken cancellationToken = default);
}
