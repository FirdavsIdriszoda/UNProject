using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace UNClient.Services;

/// <summary>
/// Состояние аутентификации на основе JWT, хранящегося в localStorage.
/// Claims разбираются из payload-части токена на стороне клиента.
/// </summary>
public class JwtAuthStateProvider : AuthenticationStateProvider
{
    public const string TokenKey = "authToken";

    // Серверный TokenService кладёт роль в claim типа ClaimTypes.Role (полный URI).
    private const string RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";
    private const string NameClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/name";

    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly LocalStorageService _storage;

    public JwtAuthStateProvider(LocalStorageService storage) => _storage = storage;

    public ValueTask<string?> GetTokenAsync() => _storage.GetItemAsync(TokenKey);

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _storage.GetItemAsync(TokenKey);
        if (string.IsNullOrWhiteSpace(token)) return Anonymous;

        var claims = ParseClaims(token).ToList();

        // Токен с истёкшим сроком считаем недействительным.
        var exp = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
        if (long.TryParse(exp, out var seconds) &&
            DateTimeOffset.FromUnixTimeSeconds(seconds) < DateTimeOffset.UtcNow)
        {
            await _storage.RemoveItemAsync(TokenKey);
            return Anonymous;
        }

        var identity = new ClaimsIdentity(claims, "jwt", NameClaimType, RoleClaimType);
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task MarkUserAsAuthenticatedAsync(string token)
    {
        await _storage.SetItemAsync(TokenKey, token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task MarkUserAsLoggedOutAsync()
    {
        await _storage.RemoveItemAsync(TokenKey);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private static IEnumerable<Claim> ParseClaims(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3) yield break;

        var payload = Base64UrlDecode(parts[1]);
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payload);
        if (dict is null) yield break;

        foreach (var (key, value) in dict)
        {
            // Нормализуем claim-ы роли и имени: имена в JWT зависят от outbound-маппинга
            // (могут прийти как "role"/"unique_name" или как полный URI).
            var type = key switch
            {
                "role" or "roles" => RoleClaimType,
                "name" or "unique_name" => NameClaimType,
                _ when key.EndsWith("/role") => RoleClaimType,
                _ when key.EndsWith("/name") => NameClaimType,
                _ => key,
            };

            if (value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.EnumerateArray())
                    yield return new Claim(type, item.ToString());
            }
            else
            {
                yield return new Claim(type, value.ToString());
            }
        }
    }

    private static string Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(s));
    }
}
