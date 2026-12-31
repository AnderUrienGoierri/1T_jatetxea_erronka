using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Jatetxea.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace Jatetxea.Api.Helpers;

/// <summary>
/// JWT Bearer tokenak (HS256) sortu eta balidatzeko laguntza-klasea.
/// Rol bidezko baimenak (RBAC) ahalbidetzen ditu: Admin, AdminIT, Kudeatzailea, Zerbitzaria, Sukaldaria...
/// </summary>
public static class JwtHelper
{
    private const string DefaultIssuer = "1T_Jatetxea_Api";
    private const string DefaultAudience = "1T_Jatetxea_Bezeroak";

    private static readonly Lazy<string> DevEphemeralSecret = new(() =>
    {
        Console.WriteLine("[WARN] JWT_SECRET_KEY ez dago konfiguratuta; Development ingurunerako gako iragankorra (CSPRNG) sortu da.");
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    });

    public static string LortuGakoa(IConfiguration config)
    {
        string? envKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
        if (!string.IsNullOrWhiteSpace(envKey) && envKey.Length >= 32)
            return envKey;

        string? cfgKey = config["Jwt:SecretKey"];
        if (!string.IsNullOrWhiteSpace(cfgKey) && cfgKey.Length >= 32)
            return cfgKey;

        string? envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
            return DevEphemeralSecret.Value;

        throw new InvalidOperationException(
            "JWT sinadura-gakoa ez dago konfiguratuta edo motzegia da. Ezarri JWT_SECRET_KEY ingurune-aldagaia (gutxienez 32 karaktere).");
    }

    public static string LortuIssuer(IConfiguration config)
        => config["Jwt:Issuer"] ?? DefaultIssuer;

    public static string LortuAudience(IConfiguration config)
        => config["Jwt:Audience"] ?? DefaultAudience;

    public static TokenValidationParameters LortuBalidazioParametroak(IConfiguration config)
    {
        var keyBytes = Encoding.UTF8.GetBytes(LortuGakoa(config));
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = LortuIssuer(config),
            ValidateAudience = true,
            ValidAudience = LortuAudience(config),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    }

    /// <summary>
    /// Langile autentifikatuarentzat HS256 JWT tokena sortzen du.
    /// </summary>
    public static (string Token, DateTime IraungitzeData) SortuTokena(Langilea langilea, IConfiguration config)
    {
        int orduak = int.TryParse(config["Jwt:IraungitzeOrduak"], out int h) && h > 0 ? h : 8;
        DateTime iraungitzea = DateTime.UtcNow.AddHours(orduak);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, langilea.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, langilea.Erabiltzailea),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, langilea.Id.ToString()),
            new Claim(ClaimTypes.Name, langilea.Izena),
            new Claim(ClaimTypes.Role, langilea.Rola),
            new Claim("erabiltzailea", langilea.Erabiltzailea),
            new Claim("saila", langilea.Saila)
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(LortuGakoa(config)));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: LortuIssuer(config),
            audience: LortuAudience(config),
            claims: claims,
            expires: iraungitzea,
            signingCredentials: credentials);

        string token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        return (token, iraungitzea);
    }
}
