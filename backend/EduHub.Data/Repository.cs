using Microsoft.EntityFrameworkCore;
namespace EduHub.Data;
public interface IRepository<T> where T:class { IQueryable<T> Query(); void Add(T item); void Remove(T item); }
public sealed class Repository<T>(AppDbContext db) : IRepository<T> where T:class { public IQueryable<T> Query()=>db.Set<T>(); public void Add(T item)=>db.Set<T>().Add(item); public void Remove(T item)=>db.Set<T>().Remove(item); }
public interface IUnitOfWork { IRepository<T> Repo<T>() where T:class; Task<int> SaveAsync(); }
public sealed class UnitOfWork(AppDbContext db):IUnitOfWork { public IRepository<T> Repo<T>() where T:class => new Repository<T>(db); public Task<int> SaveAsync()=>db.SaveChangesAsync(); }
