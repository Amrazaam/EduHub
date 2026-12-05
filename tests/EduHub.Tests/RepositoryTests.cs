using EduHub.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class RepositoryTests
{
    // A temporary, relational SQLite database; never reads the developer's SQL Server.
    [Fact] public async Task UnitOfWorkPersistsCategories()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var unit = new UnitOfWork(db);
        unit.Repo<Category>().Add(new Category { Name="Testing" });
        await unit.SaveAsync();
        db.ChangeTracker.Clear();
        Assert.Equal("Testing", (await unit.Repo<Category>().Query().SingleAsync()).Name);
    }
}
