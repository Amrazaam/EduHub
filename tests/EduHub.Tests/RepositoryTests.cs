// Verify repository and persistence behavior in tests.
using EduHub.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;
// Define the repository tests type.
public class RepositoryTests
{
    // A temporary, relational SQLite database; never reads the developer's SQL Server.
    [Fact] public async Task UnitOfWorkPersistsCategories()
    {
        // Wait for this operation to complete.
        await using var conn = new SqliteConnection("Data Source=:memory:");
        // Wait for this operation to complete.
        await conn.OpenAsync();
        // Create options for this operation.
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        // Wait for this operation to complete.
        await using var db = new AppDbContext(options);
        // Wait for this operation to complete.
        await db.Database.EnsureCreatedAsync();
        // Create unit for this operation.
        var unit = new UnitOfWork(db);
        unit.Repo<Category>().Add(new Category
        {
            Name = "Testing"
        });
        // Persist the pending database changes.
        await unit.SaveAsync();
        db.ChangeTracker.Clear();
        Assert.Equal("Testing", (await unit.Repo<Category>().Query().SingleAsync()).Name);
    }
}
