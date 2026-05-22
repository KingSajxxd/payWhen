namespace payWhen.Shared.Models;

public class Expense
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string Title { get; set; } = "";         // e.g. "Dinner at Nihonbashi"
    public decimal Amount { get; set; }              // decimal, not double — money needs precision
    public Guid PaidByUserId { get; set; }           // who actually paid the bill
    public User PaidBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    // Split type: how do we divide this expense?
    public SplitType SplitType { get; set; } = SplitType.Equal;

    // The actual splits — one record per person who owes money
    public ICollection<ExpenseSplit> Splits { get; set; } = new List<ExpenseSplit>();
}

// An enum — a fixed set of named options
// Much safer than storing strings like "equal" or "Equal" or "EQUAL" in the DB
public enum SplitType
{
    Equal,      // divide by number of people
    Percentage, // each person gets a % (must sum to 100)
    Custom      // each person gets a specific amount
}