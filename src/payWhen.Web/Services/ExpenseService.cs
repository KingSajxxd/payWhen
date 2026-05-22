namespace payWhen.Web.Services;

using System.Net.Http.Json;
using payWhen.Shared.DTOs;

public class ExpenseService
{
    private readonly HttpClient _http;

    public ExpenseService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<ExpenseDto>> GetExpenses(Guid groupId)
    {
        return await _http.GetFromJsonAsync<List<ExpenseDto>>($"api/expenses?groupId={groupId}")
               ?? new List<ExpenseDto>();
    }

    public async Task<ExpenseDto?> CreateExpense(CreateExpenseRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/expenses", request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExpenseDto>();
    }

    public async Task<bool> SettleSplit(Guid splitId)
    {
        var response = await _http.PatchAsync($"api/expenses/splits/{splitId}/settle", null);
        return response.IsSuccessStatusCode;
    }
}
