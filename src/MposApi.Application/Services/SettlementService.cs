using System.Text.Json;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public interface ISettlementService
{
    Task<Result<Contracts.Payments.SettlementResponse>> CreateForChapaPaymentAsync(
        Payment payment,
        Order order,
        Organization organization,
        Branch branch,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Payments.SettlementResponse>>> GetByOrganizationAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);
}

public sealed class SettlementService(
    IOrganizationRepository organizationRepository,
    ISettlementRepository settlementRepository,
    IUnitOfWork unitOfWork) : ISettlementService
{
    public async Task<Result<Contracts.Payments.SettlementResponse>> CreateForChapaPaymentAsync(
        Payment payment,
        Order order,
        Organization organization,
        Branch branch,
        CancellationToken cancellationToken = default)
    {
        var feePercent = organization.PlatformFeePercent;
        var platformFee = Math.Round(payment.Amount * feePercent / 100m, 2, MidpointRounding.AwayFromZero);
        var net = payment.Amount - platformFee;

        SettlementTargetType targetType;
        Guid targetId;
        string? bankSnapshot = null;

        if (organization.SettlementLevel == SettlementLevel.Branch)
        {
            targetType = SettlementTargetType.Branch;
            targetId = branch.Id;

            if (branch.BankAccount is not null)
            {
                bankSnapshot = JsonSerializer.Serialize(new
                {
                    branch.BankAccount.BankName,
                    branch.BankAccount.AccountNumber,
                    branch.BankAccount.AccountHolderName,
                    branch.BankAccount.BranchCode,
                });
            }
        }
        else
        {
            targetType = SettlementTargetType.Organization;
            targetId = organization.Id;

            if (organization.BankAccount is not null)
            {
                bankSnapshot = JsonSerializer.Serialize(new
                {
                    organization.BankAccount.BankName,
                    organization.BankAccount.AccountNumber,
                    organization.BankAccount.AccountHolderName,
                    organization.BankAccount.BranchCode,
                });
            }
        }

        var settlement = new PaymentSettlement
        {
            Id = Guid.NewGuid(),
            PaymentId = payment.Id,
            OrganizationId = organization.Id,
            GrossAmount = payment.Amount,
            PlatformFeeAmount = platformFee,
            NetMerchantAmount = net,
            SettlementTarget = targetType,
            SettlementTargetId = targetId,
            BankAccountSnapshot = bankSnapshot,
            PayoutStatus = PayoutStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        await settlementRepository.AddAsync(settlement, cancellationToken);
        payment.Settlement = settlement;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Contracts.Payments.SettlementResponse>.Success(Map(settlement));
    }

    public async Task<Result<IReadOnlyList<Contracts.Payments.SettlementResponse>>> GetByOrganizationAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<IReadOnlyList<Contracts.Payments.SettlementResponse>>.Failure("Organization not found or access denied.");
        }

        var settlements = await settlementRepository.GetByOrganizationAsync(organizationId, cancellationToken);

        return Result<IReadOnlyList<Contracts.Payments.SettlementResponse>>.Success(settlements.Select(Map).ToList());
    }

    private static Contracts.Payments.SettlementResponse Map(PaymentSettlement settlement) =>
        new(
            settlement.Id,
            settlement.PaymentId,
            settlement.GrossAmount,
            settlement.PlatformFeeAmount,
            settlement.NetMerchantAmount,
            settlement.SettlementTarget.ToString(),
            settlement.SettlementTargetId,
            settlement.PayoutStatus.ToString(),
            settlement.CreatedAt);
}
