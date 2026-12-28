using System.Linq.Expressions;
using ArtGallery.Domain.Common;

namespace ArtGallery.Repository.Interface
{
    // Generic data access for every domain entity.
    // include lets the service layer decide which navigation properties to load, e.g.
    // q => q.Include(a => a.Artist).ThenInclude(ar => ar.Artworks).
    // Insert, Update and Delete save immediately. Entities returned by Get/GetAll/GetById are tracked,
    // so a service can modify them and call SaveChanges.
    public interface IRepository<T> where T : BaseEntity
    {
        IEnumerable<T> GetAll(
            Expression<Func<T, bool>> predicate = null,
            Func<IQueryable<T>, IQueryable<T>> include = null,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null);

        T Get(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IQueryable<T>> include = null);

        // Loads only what the selector asks for, calculated by the database, e.g.
        // a => new { a.Name, Count = a.Artworks.Count } becomes a COUNT in SQL instead of loading every artwork.
        // The results are not tracked.
        List<TResult> Select<TResult>(
            Expression<Func<T, TResult>> selector,
            Expression<Func<T, bool>> predicate = null);

        T GetById(Guid id);

        T Insert(T entity);

        T Update(T entity);

        T Delete(T entity);

        void SaveChanges();
    }
}
