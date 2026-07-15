using System.Globalization;
using System.Text.Json;
using MposApi.Application.Abstractions.Integrations;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MposApi.Application.Services;

public sealed class MorInvoicePayloadBuilder
{
    public static object BuildRegisterPayload(
        Order order,
        OrganizationMorSettings mor,
        Organization organization,
        Branch branch,
        string effectiveTin,
        string transactionType)
    {
        var documentNumber = mor.DocumentNumber.ToString(CultureInfo.InvariantCulture);
        var date = DateTime.UtcNow.ToString("dd-MM-yyyy'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var itemList = order.Lines.Select((line, index) =>
        {
            decimal preTaxValue;
            decimal taxAmount;
            string taxCode;
            decimal totalLineAmount;

            if (line.Taxes.Count > 0)
            {
                (preTaxValue, taxAmount, taxCode, totalLineAmount) = TaxCalculator.MapMorLineAmounts(
                    line.UnitPrice,
                    line.Quantity,
                    line.Taxes);
            }
            else
            {
                preTaxValue = line.UnitPrice * line.Quantity;
                taxAmount = line.TaxAmount;
                taxCode = line.TaxAmount > 0 ? "VAT15" : "VAT0";
                totalLineAmount = line.LineTotal;
            }

            return new Dictionary<string, object?>
            {
                ["Discount"] = 0,
                ["ExciseTaxValue"] = 0,
                ["HarmonizationCode"] = null,
                ["NatureOfSupplies"] = "Goods",
                ["ItemCode"] = line.MenuItemId.ToString()[..8],
                ["ProductDescription"] = line.Name,
                ["PreTaxValue"] = preTaxValue,
                ["Quantity"] = line.Quantity,
                ["LineNumber"] = index + 1,
                ["TaxAmount"] = taxAmount,
                ["TaxCode"] = taxCode,
                ["TotalLineAmount"] = totalLineAmount,
                ["Unit"] = "PCS",
                ["UnitPrice"] = line.UnitPrice,
            };
        }).ToList();

        var morTaxValue = itemList.Sum(x => Convert.ToDecimal(x["TaxAmount"]));
        var morTotalValue = itemList.Sum(x => Convert.ToDecimal(x["TotalLineAmount"]));

        var buyerTin = string.IsNullOrWhiteSpace(order.CustomerTin) ? null : order.CustomerTin;
        var buyerDetails = new Dictionary<string, object?>
        {
            ["City"] = "0",
            ["Email"] = null,
            ["HouseNumber"] = null,
            ["IdNumber"] = null,
            ["IdType"] = null,
            ["Tin"] = buyerTin,
            ["LegalName"] = order.CustomerName ?? "Customer",
            ["Phone"] = order.CustomerPhone,
            ["Region"] = mor.SellerRegion,
            ["Country"] = "70",
            ["Zone"] = null,
            ["Kebele"] = null,
            ["VatNumber"] = null,
            ["Wereda"] = mor.SellerWoreda,
        };

        if (transactionType == "B2B" && string.IsNullOrWhiteSpace(buyerTin))
        {
            transactionType = "B2C";
        }

        return new Dictionary<string, object?>
        {
            ["BuyerDetails"] = buyerDetails,
            ["DocumentDetails"] = new Dictionary<string, object?>
            {
                ["DocumentNumber"] = documentNumber,
                ["Date"] = date,
                ["Type"] = "INV",
            },
            ["ItemList"] = itemList,
            ["PaymentDetails"] = new Dictionary<string, object?>
            {
                ["Mode"] = order.Payments.Any(p => p.Method is PaymentMethod.Chapa or PaymentMethod.Telebirr)
                    ? "CARD"
                    : "CASH",
                ["PaymentTerm"] = "IMMIDIATE",
            },
            ["ReferenceDetails"] = new Dictionary<string, object?>
            {
                ["PreviousIrn"] = mor.PreviousIrn ?? string.Empty,
                ["RelatedDocument"] = null,
            },
            ["SellerDetails"] = new Dictionary<string, object?>
            {
                ["City"] = null,
                ["Email"] = mor.SellerEmail,
                ["HouseNumber"] = null,
                ["LegalName"] = mor.SellerLegalName,
                ["Locality"] = null,
                ["Phone"] = mor.SellerPhone,
                ["Region"] = mor.SellerRegion,
                ["SubCity"] = null,
                ["Tin"] = effectiveTin,
                ["VatNumber"] = mor.SellerVatNumber,
                ["Wereda"] = mor.SellerWoreda,
            },
            ["SourceSystem"] = new Dictionary<string, object?>
            {
                ["CashierName"] = "MPOS",
                ["InvoiceCounter"] = mor.InvoiceCounter,
                ["SalesPersonName"] = "MPOS",
                ["SystemNumber"] = mor.SystemNumber,
                ["SystemType"] = mor.SystemType,
            },
            ["TransactionType"] = transactionType,
            ["ValueDetails"] = new Dictionary<string, object?>
            {
                ["Discount"] = null,
                ["ExciseValue"] = 0,
                ["IncomeWithholdValue"] = 0,
                ["TaxValue"] = morTaxValue,
                ["TotalValue"] = morTotalValue,
                ["TransactionWithholdValue"] = 0,
                ["InvoiceCurrency"] = "ETB",
            },
            ["Version"] = "1",
        };
    }

    public static object BuildSalesReceiptPayload(
        Order order,
        OrganizationMorSettings mor,
        string effectiveTin,
        string irn,
        Payment payment)
    {
        var receiptNumber = $"REC-{order.OrderNumber}";
        var receiptDate = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);

        return new Dictionary<string, object?>
        {
            ["ReceiptNumber"] = receiptNumber,
            ["ReceiptType"] = "Sales Receipts",
            ["Reason"] = "Payment for goods purchased",
            ["ReceiptDate"] = receiptDate,
            ["ReceiptCounter"] = mor.InvoiceCounter.ToString(CultureInfo.InvariantCulture),
            ["ManualReceiptNumber"] = order.OrderNumber,
            ["SourceSystemType"] = mor.SystemType,
            ["SourceSystemNumber"] = mor.SystemNumber,
            ["ReceiptCurrency"] = "ETB",
            ["ExchangeRate"] = null,
            ["CollectedAmount"] = payment.Amount,
            ["SellerTIN"] = effectiveTin,
            ["Invoices"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["InvoiceIRN"] = irn,
                    ["PaymentCoverage"] = "FULL",
                    ["InvoicePaidAmount"] = payment.Amount,
                    ["DiscountAmount"] = null,
                    ["RemainingAmount"] = null,
                    ["TotalAmount"] = order.TotalAmount,
                },
            },
            ["TransactionDetails"] = new Dictionary<string, object?>
            {
                ["ModeOfPayment"] = payment.Method is PaymentMethod.Chapa or PaymentMethod.Telebirr ? "Card" : "CASH",
                ["ChequeNumber"] = null,
                ["CPONumber"] = null,
                ["DocumentNumber"] = null,
                ["CollectorName"] = "MPOS",
                ["PaymentServiceProvider"] = payment.Method switch
                {
                    PaymentMethod.Chapa => "Chapa",
                    PaymentMethod.Telebirr => "Telebirr",
                    _ => "Cash",
                },
                ["OtherPaymentServiceProviderName"] = null,
                ["AccountNumber"] = null,
                ["TransactionNumber"] = payment.ChapaTxRef
                    ?? payment.TelebirrOutTradeNo
                    ?? order.OrderNumber,
            },
        };
    }
}

public interface IFiscalInvoiceService
{
    Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> SubmitForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> GetByOrderIdAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> ResendNotificationAsync(Guid userId, Guid orderId, Contracts.Invoices.ResendInvoiceNotificationRequest request, CancellationToken cancellationToken = default);

    Task RetryPendingAsync(CancellationToken cancellationToken = default);
}

public sealed class FiscalInvoiceService(
    IOrderRepository orderRepository,
    IBranchRepository branchRepository,
    IOrganizationRepository organizationRepository,
    IFiscalInvoiceRepository fiscalInvoiceRepository,
    IMorSettingsRepository morSettingsRepository,
    IMorEInvoiceClient morClient,
    IMorTokenCache morTokenCache,
    IInvoiceNotifier invoiceNotifier,
    IUnitOfWork unitOfWork,
    IConfiguration configuration,
    ILogger<FiscalInvoiceService> logger) : IFiscalInvoiceService
{
    public async Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> SubmitForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || order.Status != OrderStatus.Paid)
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Order not found or not paid.");
        }

        var existing = await fiscalInvoiceRepository.GetByOrderIdAsync(orderId, cancellationToken);

        if (existing is { Status: InvoiceStatus.Submitted })
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Success(Map(existing));
        }

        var branch = await branchRepository.GetByIdAsync(order.BranchId, cancellationToken);
        var organization = await organizationRepository.GetByIdAsync(order.OrganizationId, cancellationToken);
        var mor = await morSettingsRepository.GetByOrganizationIdAsync(order.OrganizationId, cancellationToken);

        if (branch is null || organization is null || mor is null || string.IsNullOrWhiteSpace(mor.MorClientId))
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("MOR settings not configured for organization.");
        }

        var invoice = existing ?? new FiscalInvoice
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            OrganizationId = order.OrganizationId,
            BranchId = order.BranchId,
            NotificationPhone = order.CustomerPhone,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        if (existing is null)
        {
            await fiscalInvoiceRepository.AddAsync(invoice, cancellationToken);
        }

        var effectiveTin = branch.Tin ?? organization.Tin;
        var transactionType = string.IsNullOrWhiteSpace(order.CustomerTin) ? "B2C" : "B2B";
        var baseUrl = mor.MorBaseUrl ?? configuration["Mor:BaseUrl"] ?? "https://core.mor.gov.et";
        var token = await GetAccessTokenAsync(mor, effectiveTin, baseUrl, cancellationToken);

        if (token is null)
        {
            invoice.Status = InvoiceStatus.Failed;
            invoice.FailureReason = "MOR authentication failed.";
            invoice.RetryCount++;
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure(invoice.FailureReason);
        }

        var payload = MorInvoicePayloadBuilder.BuildRegisterPayload(order, mor, organization, branch, effectiveTin, transactionType);
        var registerResult = await morClient.RegisterInvoiceAsync(token, payload, baseUrl, cancellationToken);

        if (!registerResult.Success || string.IsNullOrWhiteSpace(registerResult.Irn))
        {
            invoice.Status = InvoiceStatus.Failed;
            invoice.FailureReason = registerResult.Error ?? "MOR registration failed.";
            invoice.RetryCount++;
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure(invoice.FailureReason);
        }

        invoice.Irn = registerResult.Irn;
        invoice.SignedQr = registerResult.SignedQr;
        invoice.SignedInvoice = registerResult.SignedInvoice;
        invoice.DocumentNumber = registerResult.DocumentNumber ?? mor.DocumentNumber.ToString(CultureInfo.InvariantCulture);
        invoice.TransactionType = transactionType;
        invoice.Status = InvoiceStatus.Submitted;
        invoice.SubmittedAt = DateTime.UtcNow;
        invoice.UpdatedAt = DateTime.UtcNow;

        mor.PreviousIrn = registerResult.Irn;
        mor.DocumentNumber++;
        mor.InvoiceCounter++;
        mor.UpdatedAt = DateTime.UtcNow;

        var payment = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Completed);

        if (payment is not null)
        {
            var receiptPayload = MorInvoicePayloadBuilder.BuildSalesReceiptPayload(order, mor, effectiveTin, registerResult.Irn, payment);
            var receiptResult = await morClient.RegisterSalesReceiptAsync(token, receiptPayload, baseUrl, cancellationToken);

            if (receiptResult.Success)
            {
                invoice.SalesReceiptRrn = receiptResult.Rrn;
                invoice.SalesReceiptQr = receiptResult.Qr;
            }
            else
            {
                logger.LogWarning("Sales receipt registration failed for order {OrderId}: {Error}", orderId, receiptResult.Error);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(order.CustomerPhone))
        {
            var invoiceUrl = configuration["App:InvoicePortalBaseUrl"];

            await invoiceNotifier.SendInvoiceLinkAsync(
                order.CustomerPhone,
                order.OrderNumber,
                invoice.Irn,
                invoiceUrl is null ? null : $"{invoiceUrl.TrimEnd('/')}/{invoice.Id}",
                cancellationToken);

            invoice.NotifiedAt = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<Contracts.Invoices.FiscalInvoiceResponse>.Success(Map(invoice));
    }

    public async Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> GetByOrderIdAsync(
        Guid userId,
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Order not found or access denied.");
        }

        var invoice = await fiscalInvoiceRepository.GetByOrderIdAsync(orderId, cancellationToken);

        if (invoice is null)
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Invoice not found.");
        }

        return Result<Contracts.Invoices.FiscalInvoiceResponse>.Success(Map(invoice));
    }

    public async Task<Result<Contracts.Invoices.FiscalInvoiceResponse>> ResendNotificationAsync(
        Guid userId,
        Guid orderId,
        Contracts.Invoices.ResendInvoiceNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Order not found or access denied.");
        }

        var invoice = await fiscalInvoiceRepository.GetByOrderIdAsync(orderId, cancellationToken);

        if (invoice is null || invoice.Status != InvoiceStatus.Submitted)
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Submitted invoice not found.");
        }

        var phone = string.IsNullOrWhiteSpace(request.Phone) ? order.CustomerPhone : PhoneNormalizer.Normalize(request.Phone);

        if (string.IsNullOrWhiteSpace(phone))
        {
            return Result<Contracts.Invoices.FiscalInvoiceResponse>.Failure("Customer phone is required.");
        }

        var invoiceUrl = configuration["App:InvoicePortalBaseUrl"];

        await invoiceNotifier.SendInvoiceLinkAsync(
            phone,
            order.OrderNumber,
            invoice.Irn,
            invoiceUrl is null ? null : $"{invoiceUrl.TrimEnd('/')}/{invoice.Id}",
            cancellationToken);

        invoice.NotifiedAt = DateTime.UtcNow;
        invoice.NotificationPhone = phone;
        invoice.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Contracts.Invoices.FiscalInvoiceResponse>.Success(Map(invoice));
    }

    public async Task RetryPendingAsync(CancellationToken cancellationToken = default)
    {
        var pending = await fiscalInvoiceRepository.GetPendingRetriesAsync(10, cancellationToken);

        foreach (var invoice in pending)
        {
            await SubmitForOrderAsync(invoice.OrderId, cancellationToken);
        }
    }

    private async Task<string?> GetAccessTokenAsync(
        OrganizationMorSettings mor,
        string tin,
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var cached = await morTokenCache.GetAccessTokenAsync(mor.OrganizationId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(cached))
        {
            return cached;
        }

        var auth = await morClient.LoginAsync(new MorAuthRequest(
            mor.MorClientId!,
            mor.MorClientSecret!,
            mor.MorApiKey!,
            tin,
            baseUrl), cancellationToken);

        if (!auth.Success || string.IsNullOrWhiteSpace(auth.AccessToken))
        {
            return null;
        }

        var ttl = TimeSpan.FromSeconds(auth.ExpiresIn ?? 3500);
        await morTokenCache.SetAccessTokenAsync(mor.OrganizationId, auth.AccessToken, ttl, cancellationToken);

        if (!string.IsNullOrWhiteSpace(auth.RefreshToken))
        {
            await morTokenCache.SetRefreshTokenAsync(mor.OrganizationId, auth.RefreshToken, cancellationToken);
        }

        return auth.AccessToken;
    }

    private static Contracts.Invoices.FiscalInvoiceResponse Map(FiscalInvoice invoice) =>
        new(
            invoice.Id,
            invoice.OrderId,
            invoice.Status.ToString(),
            invoice.Irn,
            invoice.SignedQr,
            invoice.SalesReceiptRrn,
            invoice.DocumentNumber,
            invoice.TransactionType,
            invoice.FailureReason,
            invoice.SubmittedAt,
            invoice.NotifiedAt,
            invoice.NotificationPhone);
}
