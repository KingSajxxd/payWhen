namespace payWhen.Shared.DTOs;

// What the client sends to register
public class RegisterRequest
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

// What the client sends to login
public class LoginRequest
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

// What the API sends back after successful login/register
public class AuthResponse
{
    public string Token { get; set; } = "";      // JWT token — client stores this
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public Guid UserId { get; set; }
    public DateTime ExpiresAt { get; set; }      // when the token expires
}