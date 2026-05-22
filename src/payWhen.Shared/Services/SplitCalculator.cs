namespace payWhen.Shared.Services;

using payWhen.Shared.DTOs;
using payWhen.Shared.Models;

// Static class = no need to instantiate it
// Just call SplitCalculator.Calculate(...) directly
public static class SplitCalculator
{
    // Main entry point — takes the expense details, returns a dictionary
    // Key = userId, Value = how much they owe
    public static Dictionary<Guid, decimal> Calculate(
        decimal totalAmount,
        List<Guid> memberIds,
        SplitType splitType,
        List<CustomSplitEntry>? customSplits = null)
    {
        // Switch expression — cleaner than if/else
        // Each arm handles one split type
        return splitType switch
        {
            SplitType.Equal      => CalculateEqual(totalAmount, memberIds),
            SplitType.Percentage => CalculatePercentage(totalAmount, customSplits!),
            SplitType.Custom     => CalculateCustom(customSplits!),
            _                    => throw new ArgumentException($"Unknown split type: {splitType}")
        };
    }

    // Split equally among all members
    private static Dictionary<Guid, decimal> CalculateEqual(decimal total, List<Guid> memberIds)
    {
        // Round to 2 decimal places — money needs precision
        var share = Math.Round(total / memberIds.Count, 2, MidpointRounding.AwayFromZero);

        // LINQ: for each memberId, create a key-value pair → build dictionary
        return memberIds.ToDictionary(id => id, _ => share);
    }

    // Split by percentage — each person's % must be provided
    private static Dictionary<Guid, decimal> CalculatePercentage(
        decimal total,
        List<CustomSplitEntry> splits)
    {
        // Validate percentages sum to 100
        var totalPercent = splits.Sum(s => s.Percentage);
        if (Math.Abs(totalPercent - 100) > 0.01m)
            throw new InvalidOperationException("Percentages must sum to 100%");

        return splits.ToDictionary(
            s => s.UserId,
            s => Math.Round(total * (s.Percentage / 100), 2, MidpointRounding.AwayFromZero)
        );
    }

    // Custom split — each person's exact amount is provided
    private static Dictionary<Guid, decimal> CalculateCustom(List<CustomSplitEntry> splits)
    {
        return splits.ToDictionary(s => s.UserId, s => s.Amount);
    }

    // DEBT SIMPLIFICATION
    // Problem: after many expenses, you end up with a web of debts
    // e.g. A owes B $10, B owes C $10, C owes A $5
    // That's 3 transactions. We can simplify to: A pays C $5. Done.
    //
    // How it works:
    // 1. Compute each person's NET balance (total owed to them minus total they owe)
    // 2. Positive balance = they are owed money (creditor)
    // 3. Negative balance = they owe money (debtor)
    // 4. Greedily match debtors to creditors until all balances hit zero
    public static List<SettlementDto> SimplifyDebts(
        Dictionary<Guid, decimal> balances,
        Dictionary<Guid, string> userNames)  // userId → name, for the response
    {
        var settlements = new List<SettlementDto>();

        // Separate into two lists
        var creditors = balances
            .Where(b => b.Value > 0)
            .Select(b => (UserId: b.Key, Amount: b.Value))
            .ToList();

        var debtors = balances
            .Where(b => b.Value < 0)
            .Select(b => (UserId: b.Key, Amount: Math.Abs(b.Value)))  // make positive
            .ToList();

        // Mutable amounts — we reduce them as we settle
        var creditorAmounts = creditors.Select(c => c.Amount).ToList();
        var debtorAmounts   = debtors.Select(d => d.Amount).ToList();

        int i = 0, j = 0;  // i = current creditor, j = current debtor

        while (i < creditors.Count && j < debtors.Count)
        {
            // Settle as much as possible in one transaction
            var amount = Math.Min(creditorAmounts[i], debtorAmounts[j]);

            settlements.Add(new SettlementDto
            {
                FromUserId   = debtors[j].UserId,
                FromUserName = userNames.GetValueOrDefault(debtors[j].UserId, "Unknown"),
                ToUserId     = creditors[i].UserId,
                ToUserName   = userNames.GetValueOrDefault(creditors[i].UserId, "Unknown"),
                Amount       = Math.Round(amount, 2)
            });

            // Reduce remaining balances
            creditorAmounts[i] -= amount;
            debtorAmounts[j]   -= amount;

            // Move to next person if fully settled
            if (creditorAmounts[i] == 0) i++;
            if (debtorAmounts[j]   == 0) j++;
        }

        return settlements;
    }
}