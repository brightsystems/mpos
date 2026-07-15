using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MposApi.Application.Abstractions.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MposApi.Infrastructure.Auth;

public sealed class JwtTokenService(IConfiguration configuration) : ITokenService
{
    public string GenerateAccessToken(TokenUserContext context)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetSigningKey()));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresMinutes = configuration.GetValue("Jwt:AccessTokenMinutes", 30);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, context.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("session_id", context.SessionId),
        };

        if (context.OrganizationId.HasValue)
        {
            claims.Add(new Claim("org_id", context.OrganizationId.Value.ToString()));
        }

        if (context.BranchId.HasValue)
        {
            claims.Add(new Claim("branch_id", context.BranchId.Value.ToString()));
        }

        if (context.IsPlatformAdmin)
        {
            claims.Add(new Claim("platform_admin", "true"));
        }

        if (context.IsImpersonating && context.ImpersonatorId.HasValue)
        {
            claims.Add(new Claim("imp", "true"));
            claims.Add(new Claim("act", context.ImpersonatorId.Value.ToString()));
        }

        foreach (var role in context.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in context.Permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(bytes);
    }

    public string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public Guid? ValidateAccessToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidAudience = configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetSigningKey())),
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        try
        {
            var principal = handler.ValidateToken(token, parameters, out _);
            var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.TryParse(sub, out var userId) ? userId : null;
        }
        catch
        {
            return null;
        }
    }

    private string GetSigningKey()
    {
        var key = configuration["Jwt:SigningKey"];

        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");
        }

        return key;
    }
}
