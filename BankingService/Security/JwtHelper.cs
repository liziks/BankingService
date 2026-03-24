using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BankingService.Security;

/// <summary>
/// Simple JWT-like token helper using HMAC-SHA256.
/// Token format: base64(header).base64(payload).base64(signature)
/// </summary>
public static class JwtHelper
{
    private static readonly byte[] _secretKey =
        Encoding.UTF8.GetBytes("SuperSecretBankingKeyMinimum32Characters!!");

    public const string Issuer = "SecureBankService";
    public const string Audience = "BankClient";

    public static string GenerateToken(string username, string[] roles, TimeSpan lifetime)
    {
        var header = new { alg = "HS256", typ = "JWT" };
        var payload = new Dictionary<string, object>
        {
            ["sub"] = username,
            ["iss"] = Issuer,
            ["aud"] = Audience,
            ["roles"] = roles,
            ["iat"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            ["exp"] = DateTimeOffset.UtcNow.Add(lifetime).ToUnixTimeSeconds(),
            ["jti"] = Guid.NewGuid().ToString()
        };

        var headerB64 = Base64UrlEncode(JsonSerializer.Serialize(header));
        var payloadB64 = Base64UrlEncode(JsonSerializer.Serialize(payload));
        var signature = ComputeSignature($"{headerB64}.{payloadB64}");

        return $"{headerB64}.{payloadB64}.{signature}";
    }

    public static ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            // Verify signature
            var expectedSig = ComputeSignature($"{parts[0]}.{parts[1]}");
            if (expectedSig != parts[2]) return null;

            // Decode payload
            var payloadJson = Base64UrlDecode(parts[1]);
            var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadJson);
            if (payload == null) return null;

            // Check expiration
            if (payload.TryGetValue("exp", out var expElement))
            {
                var exp = DateTimeOffset.FromUnixTimeSeconds(expElement.GetInt64());
                if (exp < DateTimeOffset.UtcNow) return null;
            }

            // Check issuer
            if (payload.TryGetValue("iss", out var issElement) && issElement.GetString() != Issuer)
                return null;

            // Build ClaimsPrincipal
            var claims = new List<Claim>();
            if (payload.TryGetValue("sub", out var subElement))
                claims.Add(new Claim(ClaimTypes.Name, subElement.GetString()!));

            if (payload.TryGetValue("roles", out var rolesElement))
            {
                if (rolesElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var r in rolesElement.EnumerateArray())
                        claims.Add(new Claim(ClaimTypes.Role, r.GetString()!));
                }
                else
                {
                    claims.Add(new Claim(ClaimTypes.Role, rolesElement.GetString()!));
                }
            }

            var identity = new ClaimsIdentity(claims, "JWT");
            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  JWT VALIDATION ERROR: {ex.Message}");
            return null;
        }
    }

    public static string? GetUsername(ClaimsPrincipal principal) =>
        principal.FindFirst(ClaimTypes.Name)?.Value;

    public static string[] GetRoles(ClaimsPrincipal principal) =>
        principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();

    public static bool IsInRole(ClaimsPrincipal principal, string role) =>
        principal.IsInRole(role);

    private static string ComputeSignature(string input)
    {
        using var hmac = new HMACSHA256(_secretKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(string input) =>
        Base64UrlEncode(Encoding.UTF8.GetBytes(input));

    private static string Base64UrlEncode(byte[] input) =>
        Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Encoding.UTF8.GetString(Convert.FromBase64String(s));
    }
}
