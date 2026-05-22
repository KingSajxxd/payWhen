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
[Authorize]  // every endpoint here requires a valid JWT token
public class GroupsController : ControllerBase
{
    private readonly AppDbContext _db;

    public GroupsController(AppDbContext db)
    {
        _db = db;
    }

    // Helper — reads the user's ID from the JWT token
    // The token contains a NameIdentifier claim we set during login
    private Guid GetCurrentUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID not in token");
        return Guid.Parse(id);
    }

    // GET /api/groups — list all groups the current user is in
    [HttpGet]
    public async Task<ActionResult<List<GroupDto>>> GetMyGroups()
    {
        var userId = GetCurrentUserId();

        // LINQ query — find groups where this user is a member
        // Include() = eager loading — tells EF Core to join related tables
        var groups = await _db.Groups
            .Include(g => g.Members)
                .ThenInclude(m => m.User)       // load the User for each Member
            .Include(g => g.Expenses)
            .Where(g => g.Members.Any(m => m.UserId == userId))  // only my groups
            .ToListAsync();

        // Map to DTOs — never return raw EF entities to clients
        var result = groups.Select(g => new GroupDto
        {
            Id             = g.Id,
            Name           = g.Name,
            Description    = g.Description,
            CreatedAt      = g.CreatedAt,
            TotalExpenses  = g.Expenses.Sum(e => e.Amount),
            Members        = g.Members.Select(m => new MemberDto
            {
                UserId  = m.UserId,
                Name    = m.User.Name,
                Email   = m.User.Email,
                IsAdmin = m.IsAdmin,
                Balance = 0  // calculated separately in balances endpoint
            }).ToList()
        }).ToList();

        return Ok(result);
    }

    // POST /api/groups — create a new group
    [HttpPost]
    public async Task<ActionResult<GroupDto>> CreateGroup(CreateGroupRequest request)
    {
        var userId = GetCurrentUserId();

        var group = new Group
        {
            Id              = Guid.NewGuid(),
            Name            = request.Name,
            Description     = request.Description,
            CreatedAt       = DateTime.UtcNow,
            CreatedByUserId = userId
        };

        // Add the creator as the first member with admin rights
        var membership = new GroupMember
        {
            GroupId  = group.Id,
            UserId   = userId,
            JoinedAt = DateTime.UtcNow,
            IsAdmin  = true
        };

        _db.Groups.Add(group);
        _db.GroupMembers.Add(membership);
        await _db.SaveChangesAsync();

        // Load the creator's info to build the response
        var creator = await _db.Users.FindAsync(userId);

        return CreatedAtAction(nameof(GetMyGroups), new GroupDto
        {
            Id          = group.Id,
            Name        = group.Name,
            Description = group.Description,
            CreatedAt   = group.CreatedAt,
            Members     = new List<MemberDto>
            {
                new()
                {
                    UserId  = userId,
                    Name    = creator!.Name,
                    Email   = creator.Email,
                    IsAdmin = true,
                    Balance = 0
                }
            }
        });
    }

    // POST /api/groups/{id}/members — add someone to a group
    [HttpPost("{id}/members")]
    public async Task<IActionResult> AddMember(Guid id, AddMemberRequest request)
    {
        var userId = GetCurrentUserId();

        // Make sure the group exists and the current user is an admin
        var membership = await _db.GroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == id && m.UserId == userId);

        if (membership is null || !membership.IsAdmin)
            return Forbid();  // 403 — not allowed

        // Find the user to add by their email
        var newMember = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (newMember is null)
            return NotFound("No user found with that email");

        // Check they're not already in the group
        var alreadyMember = await _db.GroupMembers
            .AnyAsync(m => m.GroupId == id && m.UserId == newMember.Id);
        if (alreadyMember)
            return BadRequest("User is already in this group");

        _db.GroupMembers.Add(new GroupMember
        {
            GroupId  = id,
            UserId   = newMember.Id,
            JoinedAt = DateTime.UtcNow,
            IsAdmin  = false
        });

        await _db.SaveChangesAsync();
        return Ok("Member added");
    }

    // GET /api/groups/{id}/balances — who owes what in this group
    [HttpGet("{id}/balances")]
    public async Task<ActionResult<List<MemberDto>>> GetBalances(Guid id)
    {
        var userId = GetCurrentUserId();

        // Verify user is in this group
        var isMember = await _db.GroupMembers
            .AnyAsync(m => m.GroupId == id && m.UserId == userId);
        if (!isMember) return Forbid();

        // Load all expenses with their splits
        var expenses = await _db.Expenses
            .Include(e => e.Splits)
            .Where(e => e.GroupId == id)
            .ToListAsync();

        // Load all members
        var members = await _db.GroupMembers
            .Include(m => m.User)
            .Where(m => m.GroupId == id)
            .ToListAsync();

        // Calculate net balance for each member
        // Balance = total paid by them - total they owe across all expenses
        var balances = members.ToDictionary(m => m.UserId, _ => 0m);

        foreach (var expense in expenses)
        {
            // Person who paid gets a positive balance (others owe them)
            if (balances.ContainsKey(expense.PaidByUserId))
                balances[expense.PaidByUserId] += expense.Amount;

            // Each person in the split gets a negative balance (they owe)
            foreach (var split in expense.Splits)
            {
                if (balances.ContainsKey(split.UserId) && !split.IsSettled)
                    balances[split.UserId] -= split.Amount;
            }
        }

        var result = members.Select(m => new MemberDto
        {
            UserId  = m.UserId,
            Name    = m.User.Name,
            Email   = m.User.Email,
            IsAdmin = m.IsAdmin,
            Balance = Math.Round(balances[m.UserId], 2)
        }).ToList();

        return Ok(result);
    }

    // GET /api/groups/{id}/settle — simplified settlement plan
    [HttpGet("{id}/settle")]
    public async Task<ActionResult<List<SettlementDto>>> GetSettlements(Guid id)
    {
        var userId = GetCurrentUserId();

        var isMember = await _db.GroupMembers
            .AnyAsync(m => m.GroupId == id && m.UserId == userId);
        if (!isMember) return Forbid();

        // Reuse the balances logic
        var expenses = await _db.Expenses
            .Include(e => e.Splits)
            .Where(e => e.GroupId == id)
            .ToListAsync();

        var members = await _db.GroupMembers
            .Include(m => m.User)
            .Where(m => m.GroupId == id)
            .ToListAsync();

        var balances = members.ToDictionary(m => m.UserId, _ => 0m);

        foreach (var expense in expenses)
        {
            if (balances.ContainsKey(expense.PaidByUserId))
                balances[expense.PaidByUserId] += expense.Amount;

            foreach (var split in expense.Splits)
            {
                if (balances.ContainsKey(split.UserId) && !split.IsSettled)
                    balances[split.UserId] -= split.Amount;
            }
        }

        // Build userName lookup for the settlement response
        var userNames = members.ToDictionary(
            m => m.UserId,
            m => m.User.Name);

        // Run the debt simplification algorithm from our Shared library
        var settlements = SplitCalculator.SimplifyDebts(balances, userNames);

        return Ok(settlements);
    }
}