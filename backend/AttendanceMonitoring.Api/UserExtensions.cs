using System.Security.Claims;

namespace AttendanceMonitoring.Api
{
    internal static class UserExtensions
    {
        /* the signed in user's id: the token's "sub" claim, which is the identity.users id
         * (the keycloak test users are created with the seeded ids)
         */
        public static Guid GetUserId(this ClaimsPrincipal user)
            => Guid.TryParse(user.FindFirstValue("sub"), out Guid id) ? id : Guid.Empty;
    }
}
