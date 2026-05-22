namespace payWhen.Shared.DTOs;

// What the API returns when you ask for a group
public class GroupDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<MemberDto> Members { get; set; } = new();
    public decimal TotalExpenses { get; set; }  // sum of all expenses in this group
}

// A member inside a group response — just the fields clients need
public class MemberDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsAdmin { get; set; }
    public decimal Balance { get; set; }  // positive = owed money, negative = owes money
}

// What the client sends when creating a group (POST body)
public class CreateGroupRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

// What the client sends when inviting someone to a group
public class AddMemberRequest
{
    public string Email { get; set; } = "";  // find user by email, then add them
}