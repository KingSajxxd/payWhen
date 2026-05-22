namespace payWhen.Web.Services;

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using payWhen.Shared.DTOs;

// Handles login, register, storing the JWT token in browser localStorage
public class AuthService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;  // lets us call JavaScript — needed for localStorage

    public AuthService(HttpClient http, IJSRuntime js)
    {
        _http = http;
        _js = js;
    }

    // Store token in localStorage so it survives page refresh
    public async Task SaveToken(string token)
    {
        await _js.InvokeVoidAsync("localStorage.setItem", "paywhen_token", token);
        // Also set it on the HttpClient so all future requests include it
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    // Load token on app startup
    public async Task<string?> GetToken()
    {
        return await _js.InvokeAsync<string?>("localStorage.getItem", "paywhen_token");
    }

    public async Task InitializeAsync()
    {
        var token = await GetToken();
        if (token is not null)
        {
            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<bool> IsLoggedIn()
    {
        var token = await GetToken();
        return token is not null;
    }

    public async Task<AuthResponse?> Register(RegisterRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register", request);
        if (!response.IsSuccessStatusCode) return null;

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        if (result is not null) await SaveToken(result.Token);
        return result;
    }

    public async Task<AuthResponse?> Login(LoginRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", request);
        if (!response.IsSuccessStatusCode) return null;

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        if (result is not null) await SaveToken(result.Token);
        return result;
    }

    public async Task Logout()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", "paywhen_token");
        _http.DefaultRequestHeaders.Authorization = null;
    }
}