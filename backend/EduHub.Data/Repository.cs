// Provide reusable database queries and a unit of work for saving changes.
using Microsoft.EntityFrameworkCore;
namespace EduHub.Data;
// Define the operations available on a generic repository.
public interface IRepository<T> where T:class
{
    IQueryable<T> Query();
    void Add(T item);
    void Remove(T item);
}
// Define the repository type.
public sealed class Repository<T>(AppDbContext db) : IRepository<T> where T:class
{
    // Expose an Entity Framework query for this entity.
    public IQueryable<T> Query() => db.Set<T>();
    // Track a new entity for insertion.
    public void Add(T item) => db.Set<T>().Add(item);
    // Track an entity for deletion.
    public void Remove(T item) => db.Set<T>().Remove(item);
}
// Define how repositories share a single save operation.
public interface IUnitOfWork
{
    IRepository<T> Repo<T>() where T:class;
    // Persist the pending database changes.
    Task<int> SaveAsync();
}
// Define the unit of work type.
public sealed class UnitOfWork(AppDbContext db):IUnitOfWork
{
    // Create a repository for the requested entity type.
    public IRepository<T> Repo<T>() where T:class => new Repository<T>(db);
    // Save pending changes to the database.
    public Task<int> SaveAsync() => db.SaveChangesAsync();
}
