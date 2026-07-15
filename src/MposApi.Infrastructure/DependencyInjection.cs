using System.Text;
using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Auth;
using MposApi.Application.Abstractions.Integrations;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Contracts.Constants;
using MposApi.Infrastructure.Auth;
using MposApi.Infrastructure.Integrations;
using MposApi.Infrastructure.Persistence;
using MposApi.Infrastructure.Persistence.Seeding;
using MposApi.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace MposApi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<IImpersonationAuditRepository, ImpersonationAuditRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IFiscalInvoiceRepository, FiscalInvoiceRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<IMorSettingsRepository, MorSettingsRepository>();
        services.AddScoped<IPaymentSettingsRepository, PaymentSettingsRepository>();
        services.AddScoped<IChapaWebhookRepository, ChapaWebhookRepository>();
        services.AddScoped<ITaxRepository, TaxRepository>();

        services.AddScoped<IDevelopmentDataSeeder, DevelopmentDataSeeder>();

        if (configuration.GetValue("Chapa:UseMock", false))
        {
            services.AddSingleton<IChapaClient, MockChapaClient>();
        }
        else
        {
            services.AddHttpClient<IChapaClient, ChapaClient>();
        }

        if (configuration.GetValue("Telebirr:UseMock", false))
        {
            services.AddSingleton<ITelebirrClient, MockTelebirrClient>();
        }
        else
        {
            services.AddHttpClient<ITelebirrClient, TelebirrClient>();
        }

        if (configuration.GetValue("Mor:UseMock", false))
        {
            services.AddSingleton<IMorEInvoiceClient, MockMorEInvoiceClient>();
        }
        else
        {
            services.AddHttpClient<IMorEInvoiceClient, MorEInvoiceClient>();
        }
        services.AddScoped<IMorTokenCache, MorTokenCache>();
        services.AddScoped<IInvoiceNotifier, InvoiceNotifier>();

        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IOtpStore, DistributedOtpStore>();
        services.AddScoped<IShiftTokenStore, DistributedShiftTokenStore>();
        services.AddScoped<ITokenBlocklist, DistributedTokenBlocklist>();
        services.AddScoped<ISmsProvider, ConsoleSmsProvider>();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());

        var redisConnection = configuration.GetConnectionString("Redis");

        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!)),
                    ClockSkew = TimeSpan.FromMinutes(1),
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var blocklist = context.HttpContext.RequestServices.GetRequiredService<ITokenBlocklist>();
                        var jti = context.Principal?.FindFirst("jti")?.Value
                            ?? context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;

                        if (jti is not null && await blocklist.IsBlockedAsync(jti))
                        {
                            context.Fail("Token has been revoked.");
                        }
                    },
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.PlatformAdmin, policy => policy.RequireClaim("platform_admin", "true"));

        return services;
    }
}
