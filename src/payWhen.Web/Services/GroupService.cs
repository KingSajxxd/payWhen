namespace payWhen.Web.Services;

using System.Net.Http.Json;
using payWhen.Shared.DTOs;

public class GroupService
{
    private readonly HttpClient _http;

    public GroupService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<GroupDto>> GetMyGroups()
    {
        return await _http.GetFromJsonAsync<List<GroupDto>>("api/groups")
               ?? new List<GroupDto>();
    }

    public async Task<GroupDto?> CreateGroup(CreateGroupRequest request)
    {
        var response = await _http.PostAsJsonAsync("api/groups", request);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<GroupDto>();
    }

    public async Task<bool> AddMember(Guid groupId, string email)
    {
        var response = await _http.PostAsJsonAsync(
            $"api/groups/{groupId}/members",
            new AddMemberRequest { Email = email });
        return response.IsSuccessStatusCode;
    }

    public async Task<List<MemberDto>> GetBalances(Guid groupId)
    {
        return await _http.GetFromJsonAsync<List<MemberDto>>($"api/groups/{groupId}/balances")
               ?? new List<MemberDto>();
    }

    public async Task<List<SettlementDto>> GetSettlements(Guid groupId)
    {
        return await _http.GetFromJsonAsync<List<SettlementDto>>($"api/groups/{groupId}/settle")
               ?? new List<SettlementDto>();
    }
}