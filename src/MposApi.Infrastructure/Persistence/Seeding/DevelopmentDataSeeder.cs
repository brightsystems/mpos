using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Persistence.Seeding;

public interface IDevelopmentDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}

public sealed class DevelopmentDataSeeder(
    AppDbContext dbContext,
    ILogger<DevelopmentDataSeeder> logger) : IDevelopmentDataSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Development seed skipped — database already has users.");

            return;
        }

        var now = DateTime.UtcNow;

        var owner = CreateUser(SeedIds.OwnerUserId, PhoneNormalizer.Normalize(SeedIds.OwnerPhone), "Demo Owner", now);
        var manager = CreateUser(SeedIds.ManagerUserId, PhoneNormalizer.Normalize(SeedIds.ManagerPhone), "Branch Manager", now);
        var waiter = CreateUser(SeedIds.WaiterUserId, PhoneNormalizer.Normalize(SeedIds.WaiterPhone), "Abebe Waiter", now);
        var cashier = CreateUser(SeedIds.CashierUserId, PhoneNormalizer.Normalize(SeedIds.CashierPhone), "Sara Cashier", now);
        var platformAdmin = CreateUser(
            SeedIds.PlatformAdminUserId,
            PhoneNormalizer.Normalize(SeedIds.PlatformAdminPhone),
            "Platform Admin",
            now,
            isPlatformAdmin: true);

        var organization = new Organization
        {
            Id = SeedIds.OrganizationId,
            Name = SeedIds.DemoOrgName,
            Type = OrganizationType.Cafeteria,
            Tin = SeedIds.OrganizationTin,
            SettlementLevel = SettlementLevel.Organization,
            PlatformFeePercent = 2.5m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var branch = new Branch
        {
            Id = SeedIds.BranchId,
            OrganizationId = organization.Id,
            Name = "Bole Main",
            Address = "Bole Road",
            City = "Addis Ababa",
            Phone = "+251911000000",
            Timezone = "Africa/Addis_Ababa",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        organization.Branches.Add(branch);

        var morSettings = new OrganizationMorSettings
        {
            Id = SeedIds.MorSettingsId,
            OrganizationId = organization.Id,
            MorClientId = "mock-mor-client",
            MorClientSecret = "mock-mor-secret",
            MorApiKey = "mock-mor-api-key",
            SellerLegalName = SeedIds.DemoOrgName,
            SellerEmail = "demo@mpos.local",
            SellerPhone = "+251911000000",
            SellerRegion = "Addis Ababa",
            SellerWoreda = "Bole",
            SellerVatNumber = "VAT-DEMO-001",
            SystemNumber = "MPOS-DEV-001",
            SystemType = "POS",
            DocumentNumber = 1,
            InvoiceCounter = 1,
            MorBaseUrl = "http://localhost/mock-mor",
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        organization.MorSettings = morSettings;

        var paymentSettings = new OrganizationPaymentSettings
        {
            Id = Guid.NewGuid(),
            OrganizationId = organization.Id,
            EnableCash = true,
            EnableChapa = true,
            EnableTelebirr = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        organization.PaymentSettings = paymentSettings;

        var bankAccount = new OrganizationBankAccount
        {
            Id = SeedIds.BankAccountId,
            OrganizationId = organization.Id,
            BankName = "Commercial Bank of Ethiopia",
            AccountNumber = "1000123456789",
            AccountHolderName = SeedIds.DemoOrgName,
            BranchCode = "001",
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        organization.BankAccount = bankAccount;

        var vat15 = new TaxDefinition
        {
            Id = SeedIds.TaxVat15Id,
            OrganizationId = organization.Id,
            Name = "VAT 15%",
            Code = "VAT15",
            RatePercent = 15m,
            MorTaxCode = "VAT15",
            IsActive = true,
            SortOrder = 1,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var exempt = new TaxDefinition
        {
            Id = SeedIds.TaxExemptId,
            OrganizationId = organization.Id,
            Name = "Exempt",
            Code = "EXEMPT",
            RatePercent = 0m,
            MorTaxCode = "EXEMPT",
            IsActive = true,
            SortOrder = 2,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var zeroRated = new TaxDefinition
        {
            Id = SeedIds.TaxZeroRatedId,
            OrganizationId = organization.Id,
            Name = "Zero-rated",
            Code = "VAT0",
            RatePercent = 0m,
            MorTaxCode = "VAT0",
            IsActive = true,
            SortOrder = 3,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var ownerMembership = new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organization.Id,
            UserId = owner.Id,
            Role = OrganizationRole.Owner,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var managerMembership = new BranchMember
        {
            Id = Guid.NewGuid(),
            BranchId = branch.Id,
            UserId = manager.Id,
            Role = BranchRole.BranchManager,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var waiterMembership = new BranchMember
        {
            Id = Guid.NewGuid(),
            BranchId = branch.Id,
            UserId = waiter.Id,
            Role = BranchRole.Waiter,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var cashierMembership = new BranchMember
        {
            Id = Guid.NewGuid(),
            BranchId = branch.Id,
            UserId = cashier.Id,
            Role = BranchRole.Cashier,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var foodCategory = new MenuCategory
        {
            Id = SeedIds.CategoryFoodId,
            OrganizationId = organization.Id,
            Name = "Food",
            SortOrder = 1,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var drinksCategory = new MenuCategory
        {
            Id = SeedIds.CategoryDrinksId,
            OrganizationId = organization.Id,
            Name = "Drinks",
            SortOrder = 2,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var injera = CreateMenuItem(
            SeedIds.MenuInjeraId,
            organization.Id,
            foodCategory.Id,
            "Injera Combo",
            120m,
            trackInventory: true,
            sku: "FOOD-001",
            now,
            owner.Id,
            vat15);

        var tibs = CreateMenuItem(
            SeedIds.MenuTibsId,
            organization.Id,
            foodCategory.Id,
            "Tibs",
            180m,
            trackInventory: true,
            sku: "FOOD-002",
            now,
            owner.Id,
            vat15);

        var coffee = CreateMenuItem(
            SeedIds.MenuCoffeeId,
            organization.Id,
            drinksCategory.Id,
            "Ethiopian Coffee",
            45m,
            trackInventory: false,
            sku: "DRK-001",
            now,
            owner.Id,
            vat15);

        var water = CreateMenuItem(
            SeedIds.MenuWaterId,
            organization.Id,
            drinksCategory.Id,
            "Bottled Water",
            25m,
            trackInventory: false,
            sku: "DRK-002",
            now,
            owner.Id,
            zeroRated);

        foodCategory.Items.Add(injera);
        foodCategory.Items.Add(tibs);
        drinksCategory.Items.Add(coffee);
        drinksCategory.Items.Add(water);

        var injeraStock = new InventoryItem
        {
            Id = SeedIds.InventoryInjeraId,
            BranchId = branch.Id,
            MenuItemId = injera.Id,
            QuantityOnHand = 50,
            ReservedQty = 0,
            LowStockThreshold = 5,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        var tibsStock = new InventoryItem
        {
            Id = SeedIds.InventoryTibsId,
            BranchId = branch.Id,
            MenuItemId = tibs.Id,
            QuantityOnHand = 30,
            ReservedQty = 0,
            LowStockThreshold = 5,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = owner.Id,
        };

        dbContext.Users.AddRange(owner, manager, waiter, cashier, platformAdmin);
        dbContext.Organizations.Add(organization);
        dbContext.Branches.Add(branch);
        dbContext.OrganizationMembers.Add(ownerMembership);
        dbContext.BranchMembers.AddRange(managerMembership, waiterMembership, cashierMembership);
        dbContext.TaxDefinitions.AddRange(vat15, exempt, zeroRated);
        dbContext.MenuCategories.AddRange(foodCategory, drinksCategory);
        dbContext.MenuItems.AddRange(injera, tibs, coffee, water);
        dbContext.InventoryItems.AddRange(injeraStock, tibsStock);
        dbContext.OrganizationMorSettings.Add(morSettings);
        dbContext.OrganizationPaymentSettings.Add(paymentSettings);
        dbContext.OrganizationBankAccounts.Add(bankAccount);

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            """
            Development seed completed.
              Organization: {OrgName} ({OrgId})
              Branch: {BranchName} ({BranchId})
              Manager OTP phone: {ManagerPhone}
              Waiter shift QR phone: {WaiterPhone}
              Cashier phone: {CashierPhone}
              Platform admin: {AdminPhone}
            """,
            organization.Name,
            organization.Id,
            branch.Name,
            branch.Id,
            SeedIds.ManagerPhone,
            SeedIds.WaiterPhone,
            SeedIds.CashierPhone,
            SeedIds.PlatformAdminPhone);
    }

    private static User CreateUser(Guid id, string phone, string fullName, DateTime now, bool isPlatformAdmin = false) =>
        new()
        {
            Id = id,
            Phone = phone,
            FullName = fullName,
            IsPlatformAdmin = isPlatformAdmin,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };

    private static MenuItem CreateMenuItem(
        Guid id,
        Guid organizationId,
        Guid categoryId,
        string name,
        decimal price,
        bool trackInventory,
        string sku,
        DateTime now,
        Guid createdById,
        params TaxDefinition[] taxes)
    {
        var item = new MenuItem
        {
            Id = id,
            OrganizationId = organizationId,
            CategoryId = categoryId,
            Name = name,
            Description = $"{name} — demo menu item",
            Price = price,
            Sku = sku,
            TrackInventory = trackInventory,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedById = createdById,
        };

        foreach (var tax in taxes)
        {
            item.Taxes.Add(new MenuItemTax
            {
                Id = Guid.NewGuid(),
                MenuItemId = item.Id,
                TaxDefinitionId = tax.Id,
                TaxDefinition = tax,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedById = createdById,
            });
        }

        return item;
    }
}
