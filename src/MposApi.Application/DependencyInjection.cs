using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;

namespace MposApi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<Validators.OtpRequestValidator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderCheckoutService, OrderCheckoutService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IFiscalInvoiceService, FiscalInvoiceService>();
        services.AddScoped<IMorSettingsService, MorSettingsService>();
        services.AddScoped<ITaxService, TaxService>();
        services.AddScoped<IPaymentSettingsService, PaymentSettingsService>();

        return services;
    }
}
