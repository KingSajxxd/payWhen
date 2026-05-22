namespace payWhen.Shared.Models;

// One row per person per expense
// If dinner costs $120 split 3 ways, there are 3 ExpenseSplit rows
public class ExpenseSplit
{
    public Guid Id { get; set; }
    public Guid ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;

    public Guid UserId { get; set; }       // who owes this share
    public User User { get; set; } = null!;

    public decimal Amount { get; set; }    // how much they owe
    public bool IsSettled { get; set; }    // have they paid it back?
    public DateTime? SettledAt { get; set; } // when they settled (nullable — might not be settled yet)
}