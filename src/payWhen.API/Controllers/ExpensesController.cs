namespace payWhen.API.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using payWhen.API.Data;
using payWhen.Shared.DTOs;
using payWhen.Shared.Models;
using payWhen.Shared.Services;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ExpensesController(AppDbContext db)
    {
        _db = db;
    }

    private Guid GetCurrentUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();
        return Guid.Parse(id);
    }

    // GET /api/expenses?groupId={id} — list expenses for a group
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetExpenses([FromQuery] Guid groupId)
    {
        var userId = GetCurrentUserId();

        // Make sure user is in this group
        var isMember = await _db.GroupMembers
            .AnyAsync(m => m.GroupId == groupId && m.UserId == userId);
        if (!isMember) return Forbid();

        var expenses = await _db.Expenses
            .Include(e => e.PaidBy)
            .Include(e => e.Splits)
                .ThenInclude(s => s.User)
            .Where(e => e.GroupId == groupId)
            .OrderByDescending(e => e.CreatedAt)  // newest first
            .ToListAsync();

        var result = expenses.Select(e => new ExpenseDto
        {
            Id              = e.Id,
            GroupId         = e.GroupId,
            Title           = e.Title,
            Amount          = e.Amount,
            PaidByUserId    = e.PaidByUserId,
            PaidByUserName  = e.PaidBy.Name,
            CreatedAt       = e.CreatedAt,
            SplitType       = e.SplitType,
            Splits          = e.Splits.Select(s => new SplitDto
            {
                UserId    = s.UserId,
                UserName  = s.User.Name,
                Amount    = s.Amount,
                IsSettled = s.IsSettled,
                SettledAt = s.SettledAt
            }).ToList()
        }).ToList();

        return Ok(result);
    }

    // POST /api/expenses — log a new expense
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> CreateExpense(CreateExpenseRequest request)
    {
        var userId = GetCurrentUserId();

        // Verify user is in the group
        var isMember = await _db.GroupMembers
            .AnyAsync(m => m.GroupId == request.GroupId && m.UserId == userId);

            // DEBUG
    Console.WriteLine($"GroupId: {request.GroupId}");
    Console.WriteLine($"UserId: {userId}");
    Console.WriteLine($"IsMember: {isMember}");

        if (!isMember) return Forbid();

        // Get all member IDs for equal split calculation
        var memberIds = await _db.GroupMembers
            .Where(m => m.GroupId == request.GroupId)
            .Select(m => m.UserId)
            .ToListAsync();

            // DEBUG
    Console.WriteLine($"MemberIds count: {memberIds.Count}");
    foreach (var id in memberIds)
        Console.WriteLine($"  Member: {id}");

        // Calculate the splits using our shared library
        Dictionary<Guid, decimal> splitAmounts;
        try
        {
            splitAmounts = SplitCalculator.Calculate(
                request.Amount,
                memberIds,
                request.SplitType,
                request.CustomSplits.Any() ? request.CustomSplits : null
            );
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);  // e.g. "Percentages must sum to 100%"
        }

        var expense = new Expense
        {
            Id            = Guid.NewGuid(),
            GroupId       = request.GroupId,
            Title         = request.Title,
            Amount        = request.Amount,
            PaidByUserId  = userId,            // current user paid
            CreatedAt     = DateTime.UtcNow,
            SplitType     = request.SplitType
        };

        // Create one ExpenseSplit row per member
        expense.Splits = splitAmounts.Select(kvp => new ExpenseSplit
        {
            Id        = Guid.NewGuid(),
            ExpenseId = expense.Id,
            UserId    = kvp.Key,
            Amount    = kvp.Value,
            IsSettled = kvp.Key == userId  // the person who paid is already "settled"
        }).ToList();

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();

        // Load related data for the response
        var paidBy = await _db.Users.FindAsync(userId);
        var users  = await _db.Users
            .Where(u => splitAmounts.Keys.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);

        return CreatedAtAction(nameof(GetExpenses), new ExpenseDto
        {
            Id             = expense.Id,
            GroupId        = expense.GroupId,
            Title          = expense.Title,
            Amount         = expense.Amount,
            PaidByUserId   = userId,
            PaidByUserName = paidBy!.Name,
            CreatedAt      = expense.CreatedAt,
            SplitType      = expense.SplitType,
            Splits         = expense.Splits.Select(s => new SplitDto
            {
                UserId    = s.UserId,
                UserName  = users.TryGetValue(s.UserId, out var u) ? u.Name : "",
                Amount    = s.Amount,
                IsSettled = s.IsSettled
            }).ToList()
        });
    }

    // PATCH /api/expenses/splits/{splitId}/settle — mark a split as settled
    [HttpPatch("splits/{splitId}/settle")]
    public async Task<IActionResult> SettleSplit(Guid splitId)
    {
        var userId = GetCurrentUserId();

        var split = await _db.ExpenseSplits.FindAsync(splitId);

        if (split is null) return NotFound();

        // Only the person who owes can mark their own split as settled
        if (split.UserId != userId) return Forbid();

        split.IsSettled = true;
        split.SettledAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok("Settled");
    }

    // DEBUG — remove this later
[HttpGet("debug/{groupId}")]
public async Task<IActionResult> Debug(Guid groupId)
{
    var expenses = await _db.Expenses
        .Include(e => e.Splits)
        .Where(e => e.GroupId == groupId)
        .ToListAsync();

    var result = expenses.Select(e => new
    {
        e.Id,
        e.Title,
        e.Amount,
        e.PaidByUserId,
        Splits = e.Splits.Select(s => new
        {
            s.UserId,
            s.Amount,
            s.IsSettled
        })
    });

    return Ok(result);
}
}