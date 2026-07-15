namespace MposApi.Contracts.Constants;

public static class ApiHeaders
{
    public const string OrganizationId = "X-Organization-Id";

    public const string BranchId = "X-Branch-Id";

    public const string AppId = "X-App-Id";

    public const string AppSecret = "X-App-Secret";
}

public static class AuthPolicies
{
    public const string PlatformAdmin = "PlatformAdmin";

    public const string OrganizationMember = "OrganizationMember";

    public const string BranchMember = "BranchMember";
}

public static class Permissions
{
    public const string OrdersView = "orders:view";

    public const string OrdersPayCash = "orders:pay:cash";

    public const string OrdersPayChapa = "orders:pay:chapa";

    public const string OrdersPayTelebirr = "orders:pay:telebirr";
}
