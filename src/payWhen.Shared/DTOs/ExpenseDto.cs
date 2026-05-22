namespace payWhen.Shared.DTOs;

using payWhen.Shared.Models;  // we need SplitType enum from Models

// What the API returns when you ask for an expense
public class ExpenseDto
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public string PaidByUserName { get; set; } = "";  // flattened — no nested User object
    public Guid PaidByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public SplitType SplitType { get; set; }
    public List<SplitDto> Splits { get; set; } = new();
}

// One person's share inside an expense response
public class SplitDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = "";
    public decimal Amount { get; set; }
    public bool IsSettled { get; set; }
    public DateTime? SettledAt { get; set; }
}

// What the client sends when creating an expense
public class CreateExpenseRequest
{
    public string Title { get; set; } = "";
    public decimal Amount { get; set; }
    public Guid GroupId { get; set; }
    public SplitType SplitType { get; set; }  // Equal, Percentage, or Custom

    // Only needed when SplitType is Percentage or Custom
    // Leave empty for Equal split — API figures it out from group members
    public List<CustomSplitEntry> CustomSplits { get; set; } = new();
}

// One entry when doing a custom or percentage split
public class CustomSplitEntry
{
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }      // used when SplitType = Custom
    public decimal Percentage { get; set; }  // used when SplitType = Percentage
}