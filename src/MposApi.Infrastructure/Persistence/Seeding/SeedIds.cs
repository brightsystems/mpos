namespace MposApi.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fixed identifiers for local E2E testing. Safe to hardcode in Flutter/web integration tests.
/// </summary>
public static class SeedIds
{
    public static readonly Guid OwnerUserId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid ManagerUserId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid WaiterUserId = Guid.Parse("11111111-1111-1111-1111-111111111103");
    public static readonly Guid CashierUserId = Guid.Parse("11111111-1111-1111-1111-111111111104");
    public static readonly Guid PlatformAdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111199");

    public static readonly Guid OrganizationId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    public static readonly Guid BranchId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    public static readonly Guid MorSettingsId = Guid.Parse("55555555-5555-5555-5555-555555555501");
    public static readonly Guid BankAccountId = Guid.Parse("66666666-6666-6666-6666-666666666601");

    public static readonly Guid CategoryFoodId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    public static readonly Guid CategoryDrinksId = Guid.Parse("44444444-4444-4444-4444-444444444402");

    public static readonly Guid MenuInjeraId = Guid.Parse("77777777-7777-7777-7777-777777777701");
    public static readonly Guid MenuTibsId = Guid.Parse("77777777-7777-7777-7777-777777777702");
    public static readonly Guid MenuCoffeeId = Guid.Parse("77777777-7777-7777-7777-777777777703");
    public static readonly Guid MenuWaterId = Guid.Parse("77777777-7777-7777-7777-777777777704");

    public static readonly Guid InventoryInjeraId = Guid.Parse("88888888-8888-8888-8888-888888888801");
    public static readonly Guid InventoryTibsId = Guid.Parse("88888888-8888-8888-8888-888888888802");

    public static readonly Guid TaxVat15Id = Guid.Parse("99999999-9999-9999-9999-999999999901");
    public static readonly Guid TaxExemptId = Guid.Parse("99999999-9999-9999-9999-999999999902");
    public static readonly Guid TaxZeroRatedId = Guid.Parse("99999999-9999-9999-9999-999999999903");

    public const string OwnerPhone = "0911000001";
    public const string ManagerPhone = "0911000002";
    public const string WaiterPhone = "0911000003";
    public const string CashierPhone = "0911000004";
    public const string PlatformAdminPhone = "0999000001";

    public const string OrganizationTin = "0000000001";
    public const string DemoOrgName = "Demo Cafe MPOS";
}
