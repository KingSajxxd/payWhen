namespace payWhen.Shared.Models;

public class Group
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";          // e.g. "Bali Trip 2025"
    public string? Description { get; set; }         // ? means nullable — optional field
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }        // who made this group

    // EF Core navigation — one group has many members and many expenses
    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

// This is a JOIN table — it connects Users to Groups
// "Many-to-many": one user in many groups, one group has many users
public class GroupMember
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;    // null! tells compiler "trust me, EF will populate this"

    public Guid GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public DateTime JoinedAt { get; set; }
    public bool IsAdmin { get; set; }          // group creator gets admin rights
}