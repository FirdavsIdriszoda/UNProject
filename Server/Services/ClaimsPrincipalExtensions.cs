using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Server.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Идентификатор текущего пользователя из claim "sub".</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("В токене отсутствует корректный идентификатор пользователя.");
    }
}
