using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace api.Models
{
    // Extends IdentityUser which provides: Id, UserName, Email, PasswordHash,
    // PhoneNumber, and many other fields out of the box.
    // Node equivalent: extending a base Passport user model.
    // You only add properties that are specific to YOUR app here.
    public class AppUser : IdentityUser
    {
        public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();
    }
}