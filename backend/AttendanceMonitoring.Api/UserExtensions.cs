using System.Security.Claims;

namespace AttendanceMonitoring.Api;

internal static class UserExtensions
{
    /// <summary>
    /// The signed-in user's ID: the token's "sub" claim, which is the identity.users id
    /// (the Keycloak test users are created with the seeded IDs).
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
}
