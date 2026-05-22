namespace payWhen.API.Data;

using Microsoft.EntityFrameworkCore;
using payWhen.Shared.Models;

// DbContext = EF Core's bridge between your C# classes and the database
// Think of it as the translator — C# objects on one side, SQL tables on the other
public class AppDbContext : DbContext
{
    // ASP.NET Core passes the options in automatically via dependency injection
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Each DbSet<T> maps to one table in the database
    // EF Core reads these and creates the tables when you run migrations
    public DbSet<User>         Users         => Set<User>();
    public DbSet<Group>        Groups        => Set<Group>();
    public DbSet<GroupMember>  GroupMembers  => Set<GroupMember>();
    public DbSet<Expense>      Expenses      => Set<Expense>();
    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // GroupMember has a composite key — no single "Id" column
        // The combination of UserId + GroupId is what makes a row unique
        modelBuilder.Entity<GroupMember>()
            .HasKey(gm => new { gm.UserId, gm.GroupId });

        // Money columns need explicit precision
        // Without this, some databases default to float which loses cents
        modelBuilder.Entity<Expense>()
            .Property(e => e.Amount)
            .HasPrecision(18, 2);  // 18 digits total, 2 after decimal point

        modelBuilder.Entity<ExpenseSplit>()
            .Property(es => es.Amount)
            .HasPrecision(18, 2);

            // Tell EF Core the foreign key column name explicitly
        modelBuilder.Entity<Expense>()
            .HasOne(e => e.PaidBy)
            .WithMany()
            .HasForeignKey(e => e.PaidByUserId);  // map PaidByUserId → correct FK
    }
}