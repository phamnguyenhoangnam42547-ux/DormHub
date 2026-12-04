using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DormHub.Application.Abstractions;
using DormHub.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QRCoder;

namespace DormHub.Infrastructure.Security;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "DormHub";
    public string Audience { get; set; } = "DormHubClients";
    public int ExpiryMinutes { get; set; } = 120;
}

public class QrOptions
{
    public string Secret { get; set; } = string.Empty;
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public class BcryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}

public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(AppUser user)
    {
        var claims = new List<Claim>
        {
            // Raw JWT claim names: .NET 8 JwtBearer does not remap them to ClaimTypes.*
            new("sub", user.Id.ToString()),
            new("name", user.Username),
            new("role", user.Role.ToString())
        };
        if (user.StudentId is not null)
            claims.Add(new Claim("studentId", user.StudentId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var expires = _clock.UtcNow.AddMinutes(_options.ExpiryMinutes);
        var jwt = new JwtSecurityToken(_options.Issuer, _options.Audience, claims,
            notBefore: _clock.UtcNow, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}

/// <summary>
/// Gate QR token: base64url(contractId.expiresUnix) + "." + base64url(HMAC-SHA256).
/// The signature stops anyone from forging or extending a QR code; the expiry is the contract end.
/// </summary>
public class HmacQrTokenService : IQrTokenService
{
    private readonly byte[] _secret;

    public HmacQrTokenService(IOptions<QrOptions> options)
    {
        _secret = Encoding.UTF8.GetBytes(options.Value.Secret);
    }

    public string Issue(Guid contractId, DateTime expiresAtUtc)
    {
        var expUnix = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var payload = $"{contractId:N}.{expUnix}";
        return $"{Base64Url(Encoding.UTF8.GetBytes(payload))}.{Base64Url(Sign(payload))}";
    }

    public (QrValidationResult Result, QrPayload? Payload) Validate(string token, DateTime utcNow)
    {
        var parts = token.Split('.');
        if (parts.Length != 2) return (QrValidationResult.Malformed, null);

        string payload;
        byte[] signature;
        try
        {
            payload = Encoding.UTF8.GetString(FromBase64Url(parts[0]));
            signature = FromBase64Url(parts[1]);
        }
        catch (FormatException)
        {
            return (QrValidationResult.Malformed, null);
        }

        if (!CryptographicOperations.FixedTimeEquals(signature, Sign(payload)))
            return (QrValidationResult.BadSignature, null);

        var fields = payload.Split('.');
        if (fields.Length != 2 || !Guid.TryParseExact(fields[0], "N", out var contractId)
            || !long.TryParse(fields[1], out var expUnix))
            return (QrValidationResult.Malformed, null);

        var expires = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
        var data = new QrPayload(contractId, expires);
        return utcNow > expires ? (QrValidationResult.Expired, data) : (QrValidationResult.Valid, data);
    }

    private byte[] Sign(string payload) => HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes(payload));

    private static string Base64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string s)
    {
        var b64 = s.Replace('-', '+').Replace('_', '/');
        b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
        return Convert.FromBase64String(b64);
    }
}

public class QrCoderImageRenderer : IQrImageRenderer
{
    public byte[] RenderPng(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}
