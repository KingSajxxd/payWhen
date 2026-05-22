namespace payWhen.Shared.Models;

// This is a "record" — a modern C# type perfect for data.
// Records are immutable by default and auto-generate equality checks.
// Think of this as the blueprint for a row in the Users table.

public class User {
    public Guid Id {
        get; set;
    }
    public string Name{
        get; set;
    } = "";
    public string Email {
        get; set;
    } = "";
    public string PasswordHash {
        get; set;
    } = "";

    public ICollection<GroupMember> GroupMemberships {
        get; set;
    } = new List<GroupMember>();
 
}