using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace api.Extensions
{
    // Extension method on ClaimsPrincipal (the "User" object in controllers).
    // Extracts the username from JWT claims so controllers can do: User.GetUsername()
    // Node equivalent: req.user.username (set by Passport after JWT verification)
    public static class ClaimsExtensions
    {
        public static string GetUsername(this ClaimsPrincipal user)
        {
            // The "givenname" claim was set in TokenService.CreateToken() as JwtRegisteredClaimNames.GivenName
            return user.Claims.SingleOrDefault(x => x.Type.Equals("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname")).Value;
        }
    }
}