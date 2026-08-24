using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Models;

namespace api.Interfaces
{
    // Contract for the JWT token creation service.
    // Returns a signed JWT string — not async because it's pure computation (no I/O).
    public interface ITokenService
    {
        string CreateToken(AppUser user);
    }
}