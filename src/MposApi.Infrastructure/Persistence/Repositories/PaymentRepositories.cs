using MposApi.Application.Abstractions.Persistence;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MposApi.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(AppDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Payments
            .Include(x => x.Order)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Payment?> GetByChapaTxRefAsync(string txRef, CancellationToken cancellationToken = default) =>
        dbContext.Payments
            .Include(x => x.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.Taxes)
            .Include(x => x.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.MenuItem)
            .Include(x => x.Order)
            .ThenInclude(o => o.Payments)
            .FirstOrDefaultAsync(x => x.ChapaTxRef == txRef, cancellationToken);

    public Task<Payment?> GetByTelebirrOutTradeNoAsync(string outTradeNo, CancellationToken cancellationToken = default) =>
        dbContext.Payments
            .Include(x => x.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.Taxes)
            .Include(x => x.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.MenuItem)
            .Include(x => x.Order)
            .ThenInclude(o => o.Payments)
            .FirstOrDefaultAsync(x => x.TelebirrOutTradeNo == outTradeNo, cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
        dbContext.Payments.Add(payment);
}

public sealed class FiscalInvoiceRepository(AppDbContext dbContext) : IFiscalInvoiceRepository
{
    public Task<FiscalInvoice?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        dbContext.FiscalInvoices.FirstOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);

    public Task<FiscalInvoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.FiscalInvoices.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AddAsync(FiscalInvoice invoice, CancellationToken cancellationToken = default) =>
        dbContext.FiscalInvoices.Add(invoice);

    public async Task<IReadOnlyList<FiscalInvoice>> GetPendingRetriesAsync(int maxCount, CancellationToken cancellationToken = default) =>
        await dbContext.FiscalInvoices
            .Where(x => x.Status == InvoiceStatus.Failed && x.RetryCount < 5)
            .OrderBy(x => x.UpdatedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
}

public sealed class SettlementRepository(AppDbContext dbContext) : ISettlementRepository
{
    public async Task AddAsync(PaymentSettlement settlement, CancellationToken cancellationToken = default) =>
        dbContext.PaymentSettlements.Add(settlement);

    public async Task<IReadOnlyList<PaymentSettlement>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        await dbContext.PaymentSettlements
            .Where(x => x.OrganizationId == organizationId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
}

public sealed class MorSettingsRepository(AppDbContext dbContext) : IMorSettingsRepository
{
    public Task<OrganizationMorSettings?> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMorSettings.FirstOrDefaultAsync(x => x.OrganizationId == organizationId, cancellationToken);

    public async Task AddAsync(OrganizationMorSettings settings, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMorSettings.Add(settings);
}

public sealed class PaymentSettingsRepository(AppDbContext dbContext) : IPaymentSettingsRepository
{
    public Task<OrganizationPaymentSettings?> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationPaymentSettings.FirstOrDefaultAsync(x => x.OrganizationId == organizationId, cancellationToken);

    public Task AddAsync(OrganizationPaymentSettings settings, CancellationToken cancellationToken = default)
    {
        dbContext.OrganizationPaymentSettings.Add(settings);
        return Task.CompletedTask;
    }
}

public sealed class ChapaWebhookRepository(AppDbContext dbContext) : IChapaWebhookRepository
{
    public Task<ChapaWebhookEvent?> GetByEventIdAsync(string eventId, CancellationToken cancellationToken = default) =>
        dbContext.ChapaWebhookEvents.FirstOrDefaultAsync(x => x.EventId == eventId, cancellationToken);

    public async Task AddAsync(ChapaWebhookEvent webhookEvent, CancellationToken cancellationToken = default) =>
        dbContext.ChapaWebhookEvents.Add(webhookEvent);
}
