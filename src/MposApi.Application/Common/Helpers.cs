using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MposApi.Application.Common;

public static partial class PhoneNormalizer
{
    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonDigitRegex();

    public static string Normalize(string phone)
    {
        var cleaned = NonDigitRegex().Replace(phone.Trim(), string.Empty);

        if (cleaned.StartsWith('+'))
        {
            return cleaned;
        }

        if (cleaned.StartsWith("0"))
        {
            return $"+251{cleaned[1..]}";
        }

        if (cleaned.StartsWith("251"))
        {
            return $"+{cleaned}";
        }

        return $"+{cleaned}";
    }
}

public static class SecurityHelpers
{
    public static string HashOtp(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    public static bool VerifyOtp(string code, string hash) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(code)),
            Convert.FromHexString(hash));

    public static string GenerateOtpCode() =>
        RandomNumberGenerator.GetInt32(100000, 999999).ToString();

    public static string GenerateShiftToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(48);

        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static string HashShiftToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public static class PermissionResolver
{
    public static IReadOnlyList<string> ResolveBranchPermissions(string branchRole) =>
        branchRole switch
        {
            "BranchManager" =>
            [
                "orders:view",
                "orders:create",
                "orders:pay:cash",
                "orders:pay:chapa",
                "orders:pay:telebirr",
                "menu:branch:edit",
                "inventory:manage",
                "members:branch:manage",
            ],
            "Cashier" =>
            [
                "orders:view",
                "orders:create",
                "orders:pay:cash",
                "orders:pay:chapa",
                "orders:pay:telebirr",
            ],
            "Waiter" =>
            [
                "orders:view",
                "orders:create",
                "orders:pay:cash",
            ],
            _ => [],
        };

    public static IReadOnlyList<string> ResolveOrganizationPermissions(string organizationRole) =>
        organizationRole switch
        {
            "Owner" or "OrgAdmin" =>
            [
                "org:manage",
                "branches:manage",
                "menu:org:edit",
                "members:org:manage",
                "orders:view",
                "orders:create",
                "orders:pay:cash",
                "orders:pay:chapa",
                "orders:pay:telebirr",
            ],
            _ => [],
        };
}
