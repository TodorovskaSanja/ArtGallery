using System.Linq.Expressions;
using ArtGallery.Domain.Common;
using ArtGallery.Repository.Interface;

namespace ArtGallery.UnitTests.Helpers
{
    // builds a Mock<IRepository<T>> whose methods work on an in-memory list
    // "include" functions are ignored, tests set navigation properties on the objects directly
    public static class RepositoryMock
    {
        public static Mock<IRepository<T>> Create<T>(List<T> store) where T : BaseEntity
        {
            var mock = new Mock<IRepository<T>>();

            mock.Setup(r => r.GetAll(
                    It.IsAny<Expression<Func<T, bool>>>(),
                    It.IsAny<Func<IQueryable<T>, IQueryable<T>>>(),
                    It.IsAny<Func<IQueryable<T>, IOrderedQueryable<T>>>()))
                .Returns((Expression<Func<T, bool>> predicate,
                          Func<IQueryable<T>, IQueryable<T>> include,
                          Func<IQueryable<T>, IOrderedQueryable<T>> orderBy) =>
                {
                    IQueryable<T> query = store.AsQueryable();
                    if (predicate != null) query = query.Where(predicate);
                    if (orderBy != null) query = orderBy(query);
                    return query.ToList();
                });

            mock.Setup(r => r.Get(
                    It.IsAny<Expression<Func<T, bool>>>(),
                    It.IsAny<Func<IQueryable<T>, IQueryable<T>>>()))
                .Returns((Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IQueryable<T>> include) =>
                    store.AsQueryable().FirstOrDefault(predicate));

            mock.Setup(r => r.Select(
                    It.IsAny<Expression<Func<T, It.IsAnyType>>>(),
                    It.IsAny<Expression<Func<T, bool>>>()))
                .Returns(new InvocationFunc(invocation =>
                {
                    var selector = (LambdaExpression)invocation.Arguments[0];
                    var predicate = (Expression<Func<T, bool>>)invocation.Arguments[1];
                    IEnumerable<T> items = predicate == null ? store : store.AsQueryable().Where(predicate);

                    var resultType = invocation.Method.GetGenericArguments()[0];
                    var results = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(resultType));
                    var compiled = selector.Compile();
                    foreach (var item in items)
                    {
                        results.Add(compiled.DynamicInvoke(item));
                    }
                    return results;
                }));

            mock.Setup(r => r.GetById(It.IsAny<Guid>()))
                .Returns((Guid id) => store.FirstOrDefault(e => e.Id == id));

            mock.Setup(r => r.Insert(It.IsAny<T>()))
                .Returns((T entity) =>
                {
                    if (entity.Id == Guid.Empty) entity.Id = Guid.NewGuid();
                    store.Add(entity);
                    return entity;
                });

            mock.Setup(r => r.Update(It.IsAny<T>()))
                .Returns((T entity) => entity);

            mock.Setup(r => r.Delete(It.IsAny<T>()))
                .Returns((T entity) =>
                {
                    store.Remove(entity);
                    return entity;
                });

            return mock;
        }
    }
}
