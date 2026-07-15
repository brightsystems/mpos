using MposApi.Application.Abstractions;
using MposApi.Domain.Common;
using MposApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MposApi.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();

    public DbSet<BranchMember> BranchMembers => Set<BranchMember>();

    public DbSet<OrganizationBankAccount> OrganizationBankAccounts => Set<OrganizationBankAccount>();

    public DbSet<BranchBankAccount> BranchBankAccounts => Set<BranchBankAccount>();

    public DbSet<ImpersonationAuditLog> ImpersonationAuditLogs => Set<ImpersonationAuditLog>();

    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<BranchMenuOverride> BranchMenuOverrides => Set<BranchMenuOverride>();

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    public DbSet<InventoryAdjustment> InventoryAdjustments => Set<InventoryAdjustment>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<FiscalInvoice> FiscalInvoices => Set<FiscalInvoice>();

    public DbSet<PaymentSettlement> PaymentSettlements => Set<PaymentSettlement>();

    public DbSet<OrganizationMorSettings> OrganizationMorSettings => Set<OrganizationMorSettings>();

    public DbSet<OrganizationPaymentSettings> OrganizationPaymentSettings => Set<OrganizationPaymentSettings>();

    public DbSet<ChapaWebhookEvent> ChapaWebhookEvents => Set<ChapaWebhookEvent>();

    public DbSet<TaxDefinition> TaxDefinitions => Set<TaxDefinition>();

    public DbSet<MenuItemTax> MenuItemTaxes => Set<MenuItemTax>();

    public DbSet<OrderLineTax> OrderLineTaxes => Set<OrderLineTax>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(x => x.Phone).IsUnique();
            entity.Property(x => x.Phone).HasMaxLength(20);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasOne(x => x.User).WithMany(x => x.RefreshTokens).HasForeignKey(x => x.UserId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<Organization>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Tin).HasMaxLength(20);
            entity.HasOne(x => x.BankAccount).WithOne(x => x.Organization).HasForeignKey<OrganizationBankAccount>(x => x.OrganizationId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.HasOne(x => x.Organization).WithMany(x => x.Branches).HasForeignKey(x => x.OrganizationId);
            entity.HasOne(x => x.BankAccount).WithOne(x => x.Branch).HasForeignKey<BranchBankAccount>(x => x.BranchId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<OrganizationMember>(entity =>
        {
            entity.HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<BranchMember>(entity =>
        {
            entity.HasIndex(x => new { x.BranchId, x.UserId }).IsUnique();
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<ImpersonationAuditLog>(entity =>
        {
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.HasIndex(x => new { x.OrganizationId, x.BranchId, x.Name });
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.HasOne(x => x.Category).WithMany(x => x.Items).HasForeignKey(x => x.CategoryId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<BranchMenuOverride>(entity =>
        {
            entity.HasIndex(x => new { x.BranchId, x.MenuItemId }).IsUnique();
            entity.Property(x => x.PriceOverride).HasPrecision(18, 2);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasIndex(x => new { x.BranchId, x.MenuItemId }).IsUnique();
            entity.Property(x => x.QuantityOnHand).HasPrecision(18, 3);
            entity.Property(x => x.ReservedQty).HasPrecision(18, 3);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<InventoryAdjustment>(entity =>
        {
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(x => x.OrderNumber).HasMaxLength(50);
            entity.HasIndex(x => new { x.BranchId, x.OrderNumber }).IsUnique();
            entity.HasIndex(x => new { x.BranchId, x.ClientOrderId }).IsUnique().HasFilter("\"ClientOrderId\" IS NOT NULL");
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.CustomerPhone).HasMaxLength(20);
            entity.Property(x => x.CustomerTin).HasMaxLength(20);
            entity.Property(x => x.TableNumber).HasMaxLength(50);
            entity.Property(x => x.TicketNumber).HasMaxLength(20);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.PaidQuantity).HasPrecision(18, 3);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.ReceivedAmount).HasPrecision(18, 2);
            entity.Property(x => x.ChangeAmount).HasPrecision(18, 2);
            entity.HasIndex(x => x.ChapaTxRef).IsUnique().HasFilter("\"ChapaTxRef\" IS NOT NULL");
            entity.HasOne(x => x.Settlement).WithOne(x => x.Payment).HasForeignKey<PaymentSettlement>(x => x.PaymentId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<FiscalInvoice>(entity =>
        {
            entity.HasIndex(x => x.OrderId).IsUnique();
            entity.HasIndex(x => x.Irn).IsUnique().HasFilter("\"Irn\" IS NOT NULL");
            entity.HasOne(x => x.Order).WithOne(x => x.FiscalInvoice).HasForeignKey<FiscalInvoice>(x => x.OrderId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<PaymentSettlement>(entity =>
        {
            entity.HasIndex(x => x.PaymentId).IsUnique();
            entity.Property(x => x.GrossAmount).HasPrecision(18, 2);
            entity.Property(x => x.PlatformFeeAmount).HasPrecision(18, 2);
            entity.Property(x => x.NetMerchantAmount).HasPrecision(18, 2);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<OrganizationMorSettings>(entity =>
        {
            entity.HasIndex(x => x.OrganizationId).IsUnique();
            entity.HasOne(x => x.Organization).WithOne(x => x.MorSettings).HasForeignKey<OrganizationMorSettings>(x => x.OrganizationId);
            entity.Property(x => x.SellerLegalName).HasMaxLength(200);
            entity.Property(x => x.SellerEmail).HasMaxLength(200);
            entity.Property(x => x.SellerPhone).HasMaxLength(20);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<OrganizationPaymentSettings>(entity =>
        {
            entity.HasIndex(x => x.OrganizationId).IsUnique();
            entity.HasOne(x => x.Organization).WithOne(x => x.PaymentSettings).HasForeignKey<OrganizationPaymentSettings>(x => x.OrganizationId);
            entity.Property(x => x.TelebirrFabricAppId).HasMaxLength(100);
            entity.Property(x => x.TelebirrMerchantAppId).HasMaxLength(100);
            entity.Property(x => x.TelebirrMerchantCode).HasMaxLength(50);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<ChapaWebhookEvent>(entity =>
        {
            entity.HasIndex(x => x.EventId).IsUnique();
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<TaxDefinition>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Code).HasMaxLength(50);
            entity.Property(x => x.MorTaxCode).HasMaxLength(50);
            entity.Property(x => x.RatePercent).HasPrecision(9, 4);
            entity.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasOne(x => x.Organization).WithMany(x => x.TaxDefinitions).HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<MenuItemTax>(entity =>
        {
            entity.HasIndex(x => new { x.MenuItemId, x.TaxDefinitionId }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasOne(x => x.MenuItem).WithMany(x => x.Taxes).HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.TaxDefinition).WithMany(x => x.MenuItemTaxes).HasForeignKey(x => x.TaxDefinitionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        modelBuilder.Entity<OrderLineTax>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Code).HasMaxLength(50);
            entity.Property(x => x.MorTaxCode).HasMaxLength(50);
            entity.Property(x => x.RatePercent).HasPrecision(9, 4);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.OrderLine).WithMany(x => x.Taxes).HasForeignKey(x => x.OrderLineId).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class TenantContext : ITenantContext
{
    public Guid? OrganizationId { get; private set; }

    public Guid? BranchId { get; private set; }

    public bool HasOrganization => OrganizationId.HasValue;

    public bool HasBranch => BranchId.HasValue;

    public void Set(Guid? organizationId, Guid? branchId)
    {
        OrganizationId = organizationId;
        BranchId = branchId;
    }
}

public sealed class CurrentUser : ICurrentUser
{
    public Guid UserId { get; private set; }

    public string? SessionId { get; private set; }

    public bool IsPlatformAdmin { get; private set; }

    public bool IsImpersonating { get; private set; }

    public Guid? ImpersonatorId { get; private set; }

    public IReadOnlyList<string> Roles { get; private set; } = [];

    public IReadOnlyList<string> Permissions { get; private set; } = [];

    public void Set(
        Guid userId,
        string? sessionId,
        bool isPlatformAdmin,
        bool isImpersonating,
        Guid? impersonatorId,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions)
    {
        UserId = userId;
        SessionId = sessionId;
        IsPlatformAdmin = isPlatformAdmin;
        IsImpersonating = isImpersonating;
        ImpersonatorId = impersonatorId;
        Roles = roles;
        Permissions = permissions;
    }
}
