using System.Linq.Expressions;

using Compila.Net.Utils.Entity;

using Microsoft.EntityFrameworkCore;

namespace Compila.AspNetCore.Utils.Infrastructure.Persistence
{
    public abstract class RepositoryBase<T> : IRepositoryBase<T> where T : class, IEntity
    {
        protected readonly DbContext _dbContext;

        protected RepositoryBase(DbContext dbContext)
        {
            ArgumentNullException.ThrowIfNull(dbContext);
            _dbContext = dbContext;
        }

        protected DbSet<T> EntitySet => _dbContext.Set<T>();

        public virtual IQueryable<T> FindAll(bool trackChanges = false) =>
            trackChanges ? EntitySet : EntitySet.AsNoTracking();

        public virtual IQueryable<T> FindByCondition(Expression<Func<T, bool>> expression, bool trackChanges = false) =>
            FindAll(trackChanges).Where(expression);

        public virtual void Create(T entity) => EntitySet.Add(entity);
        public virtual void Update(T entity) => EntitySet.Update(entity);
        public virtual void Delete(T entity) => EntitySet.Remove(entity);
    }
}
