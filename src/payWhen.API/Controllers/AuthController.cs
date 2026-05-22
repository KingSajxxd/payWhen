namespace payWhen.API.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using payWhen.API.Data;
using payWhen.API.Services;
using payWhen.Shared.DTOs;
using payWhen.Shared.Models;

// [ApiController] = enables automatic model validation, better error responses
// [Route] = all endpoints here start with /auth
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;

    // Constructor injection — ASP.NET Core provides these automatically
    public AuthController(AppDbContext db, TokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        // Check if email already exists
        // AnyAsync = efficient — doesn't load the full user, just checks existence
        var exists = await _db.Users.AnyAsync(u => u.Email == request.Email);
        if (exists)
            return BadRequest("Email already registered");  // 400 response

        var user = new User
        {
            Id           = Guid.NewGuid(),
            Name         = request.Name,
            Email        = request.Email,
            // BCrypt hashes the password — never store plain text
            // The hash includes a random salt, so same password = different hash each time
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();  // writes to database

        var token = _tokenService.GenerateToken(user);

        // 201 Created — standard response for successful resource creation
        return CreatedAtAction(nameof(Register), new AuthResponse
        {
            Token     = token,
            Name      = user.Name,
            Email     = user.Email,
            UserId    = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        // Find user by email — FirstOrDefaultAsync returns null if not found
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

        // Verify returns false if user not found OR password doesn't match
        // We give the same error for both — don't tell attackers which one failed
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized("Invalid email or password");  // 401 response

        var token = _tokenService.GenerateToken(user);

        return Ok(new AuthResponse
        {
            Token     = token,
            Name      = user.Name,
            Email     = user.Email,
            UserId    = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
    }
}