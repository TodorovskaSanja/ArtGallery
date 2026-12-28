using System.Linq.Expressions;
using ArtGallery.Domain.Common;
using ArtGallery.Repository.Interface;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Repository.Implementation;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    private readonly ApplicationDbContext _context;
    private readonly DbSet<T> _entities;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
        _entities = context.Set<T>();
    }

    public IEnumerable<T> GetAll(
        Expression<Func<T, bool>> predicate = null,
        Func<IQueryable<T>, IQueryable<T>> include = null,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null)
    {
        IQueryable<T> query = _entities;

        if (include != null)
        {
            query = include(query);
        }

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        if (orderBy != null)
        {
            query = orderBy(query);
        }

        return query.ToList();
    }

    public T Get(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IQueryable<T>> include = null)
    {
        IQueryable<T> query = _entities;

        if (include != null)
        {
            query = include(query);
        }

        return query.FirstOrDefault(predicate);
    }

    public List<TResult> Select<TResult>(
        Expression<Func<T, TResult>> selector,
        Expression<Func<T, bool>> predicate = null)
    {
        IQueryable<T> query = _entities.AsNoTracking();

        if (predicate != null)
        {
            query = query.Where(predicate);
        }

        return query.Select(selector).ToList();
    }

    public T GetById(Guid id)
    {
        return _entities.Find(id);
    }

    public T Insert(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _entities.Add(entity);
        _context.SaveChanges();
        return entity;
    }

    public T Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // Tracked entities (loaded through this repository) only need saving;
        // detached ones (e.g. built by model binding) are attached as modified.
        if (_context.Entry(entity).State == EntityState.Detached)
        {
            _entities.Update(entity);
        }

        _context.SaveChanges();
        return entity;
    }

    public T Delete(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _entities.Remove(entity);
        _context.SaveChanges();
        return entity;
    }

    public void SaveChanges()
    {
        _context.SaveChanges();
    }
}

