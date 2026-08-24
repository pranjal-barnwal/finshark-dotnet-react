using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using api.Interfaces;
using api.Models;
using Microsoft.IdentityModel.Tokens;

namespace api.Service
{
    // Creates JWT tokens for authenticated users.
    // Node equivalent: the jwt.sign() call in your auth controller/service.
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _config;
        // SymmetricSecurityKey: the same key is used to sign AND verify tokens (HMAC).
        // Asymmetric (RSA) would use a private key to sign and public key to verify.
        private readonly SymmetricSecurityKey _key;

        // IConfiguration is injected by DI — reads from appsettings.json.
        // Node equivalent: process.env or dotenv config
        public TokenService(IConfiguration config)
        {
            _config = config;
            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:SigningKey"]));
        }

        // Builds and returns a signed JWT string.
        // Node equivalent: jwt.sign({ email, username }, SECRET, { expiresIn: '7d' })
        public string CreateToken(AppUser user)
        {
            // Claims = data embedded in the JWT payload.
            // These are readable by anyone (base64-decoded), but tamper-proof (signature).
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.GivenName, user.UserName)
            };

            // HMAC-SHA512 signing — stronger than HS256 but same concept
            var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha512Signature);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddDays(7),
                SigningCredentials = creds,
                // Issuer/Audience must match what's validated in Program.cs
                Issuer = _config["JWT:Issuer"],
                Audience = _config["JWT:Audience"]
            };

            var tokenHandler = new JwtSecurityTokenHandler();

            var token = tokenHandler.CreateToken(tokenDescriptor);

            // Serializes the token object to a compact JWT string (header.payload.signature)
            return tokenHandler.WriteToken(token);
        }
    }
}