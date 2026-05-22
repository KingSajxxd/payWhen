namespace payWhen.API.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using payWhen.Shared.Models;

// This service has one job — generate JWT tokens
// A JWT token is like a signed ID card. The server signs it, clients carry it.
// Every request after login includes this token so the API knows who you are.
public class TokenService
{
    private readonly IConfiguration _config;

    // IConfiguration is injected automatically — reads from appsettings.json
    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user)
    {
        // Claims = facts we embed inside the token
        // Anyone with the token can read these (they're base64 encoded, not encrypted)
        // But nobody can FAKE them — they're cryptographically signed
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),  // user's ID
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
        };

        // The signing key — must match what's in appsettings.json
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        // HMAC SHA256 — the algorithm used to sign the token
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer:   _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims:   claims,
            expires:  DateTime.UtcNow.AddDays(7),  // token valid for 7 days
            signingCredentials: creds
        );

        // Serialize the token to a string — this is what we send to the client
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}