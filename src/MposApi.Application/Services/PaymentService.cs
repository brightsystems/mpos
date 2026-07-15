using MposApi.Application.Abstractions.Integrations;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Constants;
using MposApi.Contracts.Payments;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MposApi.Application.Services;

public interface IPaymentService
{
    Task<Result<ChapaPaymentInitResponse>> InitiateChapaAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid orderId,
        InitiateChapaPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TelebirrPaymentInitResponse>> InitiateTelebirrAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid orderId,
        InitiateTelebirrPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PaymentStatusResponse>> GetPaymentStatusAsync(Guid userId, Guid paymentId, CancellationToken cancellationToken = default);

    Task<Result> HandleChapaWebhookAsync(ChapaWebhookPayload payload, string? rawBody, CancellationToken cancellationToken = default);

    Task<Result> HandleTelebirrWebhookAsync(TelebirrWebhookPayload payload, string? rawBody, CancellationToken cancellationToken = default);
}

public sealed class PaymentService(
    IOrderRepository orderRepository,
    IBranchRepository branchRepository,
    IOrganizationRepository organizationRepository,
    IPaymentRepository paymentRepository,
    IChapaWebhookRepository chapaWebhookRepository,
    IChapaClient chapaClient,
    ITelebirrClient telebirrClient,
    IPaymentSettingsService paymentSettingsService,
    IOrderCheckoutService orderCheckoutService,
    ISettlementService settlementService,
    IFiscalInvoiceService fiscalInvoiceService,
    IUnitOfWork unitOfWork,
    IConfiguration configuration,
    ILogger<PaymentService> logger) : IPaymentService
{
    public async Task<Result<ChapaPaymentInitResponse>> InitiateChapaAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid orderId,
        InitiateChapaPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersPayChapa))
        {
            return Result<ChapaPaymentInitResponse>.Failure("Chapa payments are not allowed for your role.");
        }

        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<ChapaPaymentInitResponse>.Failure("Order not found or access denied.");
        }

        var paymentSettings = await paymentSettingsService.GetOrCreateAsync(order.OrganizationId, cancellationToken);
        var chapaBlock = PaymentSettingsService.RefuseChapaIfDisabled(paymentSettings);
        if (chapaBlock is not null)
        {
            return Result<ChapaPaymentInitResponse>.Failure(chapaBlock);
        }

        var validation = await orderCheckoutService.ValidateOrderForPaymentAsync(order, request.CustomerPhone, cancellationToken);

        if (!validation.IsSuccess)
        {
            return Result<ChapaPaymentInitResponse>.Failure(validation.Error ?? "Invalid order.");
        }

        var pendingChapa = order.Payments.FirstOrDefault(p => p.Method == PaymentMethod.Chapa && p.Status == PaymentStatus.Pending);

        if (pendingChapa?.ChapaCheckoutUrl is not null)
        {
            return Result<ChapaPaymentInitResponse>.Success(new ChapaPaymentInitResponse(
                pendingChapa.Id,
                pendingChapa.ChapaTxRef!,
                pendingChapa.ChapaCheckoutUrl,
                pendingChapa.Amount));
        }

        order.CustomerPhone = PhoneNormalizer.Normalize(request.CustomerPhone);
        order.CustomerName = request.CustomerName?.Trim();
        order.CustomerTin = request.CustomerTin?.Trim();
        order.UpdatedAt = DateTime.UtcNow;

        var txRef = $"mpos-{order.Id:N}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        var callbackUrl = configuration["Chapa:CallbackUrl"] ?? $"{configuration["App:PublicBaseUrl"]}/api/v1/webhooks/chapa";
        var returnUrl = configuration["Chapa:ReturnUrl"] ?? configuration["App:PublicBaseUrl"] ?? "https://localhost";

        string? checkoutUrl = null;

        if (!request.UseNativeSdk)
        {
            var names = SplitName(request.CustomerName);
            var init = await chapaClient.InitializePaymentAsync(new ChapaInitializeRequest(
                order.TotalAmount,
                configuration["Chapa:Currency"] ?? "ETB",
                request.CustomerEmail ?? $"{order.CustomerPhone}@mpos.local",
                names.FirstName,
                names.LastName,
                order.CustomerPhone!,
                txRef,
                callbackUrl,
                returnUrl), cancellationToken);

            if (!init.Success || string.IsNullOrWhiteSpace(init.CheckoutUrl))
            {
                return Result<ChapaPaymentInitResponse>.Failure(init.Message ?? "Failed to initialize Chapa payment.");
            }

            checkoutUrl = init.CheckoutUrl;
        }

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Method = PaymentMethod.Chapa,
            Status = PaymentStatus.Pending,
            Amount = order.TotalAmount,
            ChapaTxRef = txRef,
            ChapaCheckoutUrl = checkoutUrl,
            CreatedById = userId,
        };

        await paymentRepository.AddAsync(payment, cancellationToken);
        order.Payments.Add(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ChapaPaymentInitResponse>.Success(new ChapaPaymentInitResponse(
            payment.Id,
            txRef,
            checkoutUrl ?? string.Empty,
            order.TotalAmount));
    }

    public async Task<Result<TelebirrPaymentInitResponse>> InitiateTelebirrAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid orderId,
        InitiateTelebirrPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersPayTelebirr))
        {
            return Result<TelebirrPaymentInitResponse>.Failure("Telebirr payments are not allowed for your role.");
        }

        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<TelebirrPaymentInitResponse>.Failure("Order not found or access denied.");
        }

        var paymentSettings = await paymentSettingsService.GetOrCreateAsync(order.OrganizationId, cancellationToken);
        var telebirrBlock = PaymentSettingsService.RefuseTelebirrIfUnavailable(
            paymentSettings,
            configuration.GetValue("Telebirr:UseMock", false));
        if (telebirrBlock is not null)
        {
            return Result<TelebirrPaymentInitResponse>.Failure(telebirrBlock);
        }

        var validation = await orderCheckoutService.ValidateOrderForPaymentAsync(order, request.CustomerPhone, cancellationToken);
        if (!validation.IsSuccess)
        {
            return Result<TelebirrPaymentInitResponse>.Failure(validation.Error ?? "Invalid order.");
        }

        var pending = order.Payments.FirstOrDefault(p => p.Method == PaymentMethod.Telebirr && p.Status == PaymentStatus.Pending);
        if (pending?.TelebirrCheckoutUrl is not null && pending.TelebirrOutTradeNo is not null)
        {
            return Result<TelebirrPaymentInitResponse>.Success(new TelebirrPaymentInitResponse(
                pending.Id,
                pending.TelebirrOutTradeNo,
                pending.TelebirrCheckoutUrl,
                pending.Amount));
        }

        order.CustomerPhone = PhoneNormalizer.Normalize(request.CustomerPhone);
        order.CustomerName = request.CustomerName?.Trim();
        order.CustomerTin = request.CustomerTin?.Trim();
        order.UpdatedAt = DateTime.UtcNow;

        var outTradeNo = $"TB{order.Id:N}{DateTime.UtcNow:yyMMddHHmmss}"[..32];
        var notifyUrl = configuration["Telebirr:NotifyUrl"] ?? $"{configuration["App:PublicBaseUrl"]}/api/v1/webhooks/telebirr";
        var returnUrl = configuration["Telebirr:ReturnUrl"] ?? configuration["App:PublicBaseUrl"] ?? "https://localhost";

        var credentials = ResolveTelebirrCredentials(paymentSettings);
        var init = await telebirrClient.InitializePaymentAsync(
            new TelebirrInitializeRequest(
                credentials,
                order.TotalAmount,
                outTradeNo,
                $"Order {order.OrderNumber}",
                notifyUrl,
                returnUrl),
            cancellationToken);

        if (!init.Success || string.IsNullOrWhiteSpace(init.CheckoutUrl))
        {
            return Result<TelebirrPaymentInitResponse>.Failure(init.Message ?? "Failed to initialize Telebirr payment.");
        }

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Method = PaymentMethod.Telebirr,
            Status = PaymentStatus.Pending,
            Amount = order.TotalAmount,
            TelebirrOutTradeNo = outTradeNo,
            TelebirrPrepayId = init.PrepayId,
            TelebirrCheckoutUrl = init.CheckoutUrl,
            CreatedById = userId,
        };

        await paymentRepository.AddAsync(payment, cancellationToken);
        order.Payments.Add(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TelebirrPaymentInitResponse>.Success(new TelebirrPaymentInitResponse(
            payment.Id,
            outTradeNo,
            init.CheckoutUrl,
            order.TotalAmount));
    }

    public async Task<Result<PaymentStatusResponse>> GetPaymentStatusAsync(
        Guid userId,
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);

        if (payment is null)
        {
            return Result<PaymentStatusResponse>.Failure("Payment not found.");
        }

        var order = payment.Order ?? await orderRepository.GetByIdAsync(payment.OrderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<PaymentStatusResponse>.Failure("Access denied.");
        }

        if (configuration.GetValue("Chapa:UseMock", false) &&
            payment.Method == PaymentMethod.Chapa &&
            payment.Status == PaymentStatus.Pending &&
            !string.IsNullOrWhiteSpace(payment.ChapaTxRef))
        {
            await HandleChapaWebhookAsync(
                new ChapaWebhookPayload("charge.success", payment.ChapaTxRef, "success", $"MOCK-REF-{payment.ChapaTxRef}"),
                null,
                cancellationToken);

            payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
            if (payment is null)
            {
                return Result<PaymentStatusResponse>.Failure("Payment not found.");
            }
        }

        if (configuration.GetValue("Telebirr:UseMock", false) &&
            payment.Method == PaymentMethod.Telebirr &&
            payment.Status == PaymentStatus.Pending &&
            !string.IsNullOrWhiteSpace(payment.TelebirrOutTradeNo))
        {
            await HandleTelebirrWebhookAsync(
                new TelebirrWebhookPayload(
                    payment.TelebirrOutTradeNo,
                    payment.TelebirrOutTradeNo,
                    $"MOCK-TRANS-{payment.TelebirrOutTradeNo}",
                    "Completed",
                    payment.Amount.ToString("0.00"),
                    null),
                null,
                cancellationToken);

            payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
            if (payment is null)
            {
                return Result<PaymentStatusResponse>.Failure("Payment not found.");
            }
        }

        return Result<PaymentStatusResponse>.Success(MapPayment(payment));
    }

    public async Task<Result> HandleChapaWebhookAsync(
        ChapaWebhookPayload payload,
        string? rawBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(payload.TxRef))
        {
            return Result.Failure("Missing transaction reference.");
        }

        var eventId = $"{payload.TxRef}:{payload.Status}:{payload.Reference}";
        var existingEvent = await chapaWebhookRepository.GetByEventIdAsync(eventId, cancellationToken);
        if (existingEvent is not null)
        {
            return Result.Success();
        }

        await chapaWebhookRepository.AddAsync(new ChapaWebhookEvent
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            TxRef = payload.TxRef,
            Status = payload.Status ?? "unknown",
            RawPayload = rawBody,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        }, cancellationToken);

        if (!string.Equals(payload.Status, "success", StringComparison.OrdinalIgnoreCase))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var payment = await paymentRepository.GetByChapaTxRefAsync(payload.TxRef, cancellationToken);
        if (payment is null)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure("Payment not found.");
        }

        if (payment.Status == PaymentStatus.Completed)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var verify = await chapaClient.VerifyPaymentAsync(payload.TxRef, cancellationToken);
        if (!verify.Success)
        {
            logger.LogWarning("Chapa verify failed for {TxRef}", payload.TxRef);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure("Payment verification failed.");
        }

        var order = payment.Order ?? await orderRepository.GetByIdAsync(payment.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure("Order not found.");
        }

        payment.Status = PaymentStatus.Completed;
        payment.ChapaReference = verify.Reference ?? payload.Reference;
        payment.PaidAt = DateTime.UtcNow;
        payment.UpdatedAt = DateTime.UtcNow;

        return await CompleteElectronicPaymentAsync(payment, order, eventId, cancellationToken);
    }

    public async Task<Result> HandleTelebirrWebhookAsync(
        TelebirrWebhookPayload payload,
        string? rawBody,
        CancellationToken cancellationToken = default)
    {
        var outTradeNo = payload.OutTradeNo ?? payload.MerchOrderId;
        if (string.IsNullOrWhiteSpace(outTradeNo))
        {
            return Result.Failure("Missing Telebirr order reference.");
        }

        var eventId = $"telebirr:{outTradeNo}:{payload.TradeStatus}:{payload.TransId}";
        var existingEvent = await chapaWebhookRepository.GetByEventIdAsync(eventId, cancellationToken);
        if (existingEvent is not null)
        {
            return Result.Success();
        }

        await chapaWebhookRepository.AddAsync(new ChapaWebhookEvent
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            TxRef = outTradeNo,
            Status = payload.TradeStatus ?? "unknown",
            RawPayload = rawBody,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        }, cancellationToken);

        var isSuccess = string.Equals(payload.TradeStatus, "Completed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(payload.TradeStatus, "Success", StringComparison.OrdinalIgnoreCase)
            || string.Equals(payload.TradeStatus, "PAY_SUCCESS", StringComparison.OrdinalIgnoreCase);

        if (!isSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var payment = await paymentRepository.GetByTelebirrOutTradeNoAsync(outTradeNo, cancellationToken);
        if (payment is null)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure("Payment not found.");
        }

        if (payment.Status == PaymentStatus.Completed)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var order = payment.Order ?? await orderRepository.GetByIdAsync(payment.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure("Order not found.");
        }

        if (!configuration.GetValue("Telebirr:UseMock", false))
        {
            var settings = await paymentSettingsService.GetOrCreateAsync(order.OrganizationId, cancellationToken);
            var verify = await telebirrClient.VerifyPaymentAsync(ResolveTelebirrCredentials(settings), outTradeNo, cancellationToken);
            if (!verify.Success)
            {
                logger.LogWarning("Telebirr verify failed for {OutTradeNo}", outTradeNo);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Failure("Payment verification failed.");
            }
        }

        payment.Status = PaymentStatus.Completed;
        payment.PaidAt = DateTime.UtcNow;
        payment.UpdatedAt = DateTime.UtcNow;

        return await CompleteElectronicPaymentAsync(payment, order, eventId, cancellationToken);
    }

    private async Task<Result> CompleteElectronicPaymentAsync(
        Payment payment,
        Order order,
        string eventId,
        CancellationToken cancellationToken)
    {
        var complete = await orderCheckoutService.CompletePaidOrderAsync(
            order,
            payment,
            payment.CreatedById ?? Guid.Empty,
            cancellationToken);

        if (!complete.IsSuccess)
        {
            return complete;
        }

        var branch = await branchRepository.GetByIdAsync(order.BranchId, cancellationToken);
        var organization = await organizationRepository.GetByIdAsync(order.OrganizationId, cancellationToken);

        if (branch is not null && organization is not null)
        {
            await settlementService.CreateForChapaPaymentAsync(payment, order, organization, branch, cancellationToken);
        }

        var webhook = await chapaWebhookRepository.GetByEventIdAsync(eventId, cancellationToken);
        if (webhook is not null)
        {
            webhook.Processed = true;
            webhook.ProcessedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        _ = Task.Run(async () =>
        {
            try
            {
                await fiscalInvoiceService.SubmitForOrderAsync(order.Id, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fiscal invoice submission failed for order {OrderId}", order.Id);
            }
        }, cancellationToken);

        return Result.Success();
    }

    private TelebirrCredentials ResolveTelebirrCredentials(OrganizationPaymentSettings settings)
    {
        var useMock = configuration.GetValue("Telebirr:UseMock", false);
        return new TelebirrCredentials(
            settings.TelebirrFabricAppId ?? (useMock ? "mock-fabric-app" : string.Empty),
            settings.TelebirrFabricAppSecret ?? (useMock ? "mock-fabric-secret" : string.Empty),
            settings.TelebirrMerchantAppId ?? (useMock ? "mock-merchant-app" : string.Empty),
            settings.TelebirrMerchantCode ?? (useMock ? "000000" : string.Empty),
            settings.TelebirrPrivateKeyPem ?? (useMock ? DummyPrivateKey : string.Empty),
            settings.TelebirrBaseUrl
                ?? configuration["Telebirr:BaseUrl"]
                ?? "https://developerportal.ethiotelebirr.et:38443/apiaccess/payment/gateway",
            settings.TelebirrWebBaseUrl
                ?? configuration["Telebirr:WebBaseUrl"]
                ?? "https://developerportal.ethiotelebirr.et:38443/payment/web/paygate?");
    }

    // Used only for mock path when org has not stored a PEM yet.
    private const string DummyPrivateKey =
        """
        -----BEGIN RSA PRIVATE KEY-----
        MIIEpAIBAAKCAQEA0Z3VS5JJcds3xfn/ygWyF6PZaGYK/VnVuW/5Z0WJm3kQxWQ1
        PLACEHOLDER_NOT_USED_IN_MOCK_MODExxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
        -----END RSA PRIVATE KEY-----
        """;

    private static PaymentStatusResponse MapPayment(Payment payment) =>
        new(
            payment.Id,
            payment.OrderId,
            payment.Method.ToString(),
            payment.Status.ToString(),
            payment.Amount,
            payment.ChapaTxRef ?? payment.TelebirrOutTradeNo,
            payment.ChapaCheckoutUrl ?? payment.TelebirrCheckoutUrl,
            payment.PaidAt);

    private static (string FirstName, string LastName) SplitName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return ("Customer", "MPOS");
        }

        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);

        return parts.Length switch
        {
            1 => (parts[0], "MPOS"),
            _ => (parts[0], parts[1]),
        };
    }
}
