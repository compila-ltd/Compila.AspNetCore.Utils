using Compila.Net.Utils.Entity;

using Microsoft.EntityFrameworkCore;

namespace Compila.AspNetCore.Utils.Infrastructure.Persistence
{
    public abstract class BaseRepositoryManager : IBaseRepositoryManager
    {
        protected readonly DbContext _dbContext;

        protected BaseRepositoryManager(DbContext dbContext)
        {
            ArgumentNullException.ThrowIfNull(dbContext);
            _dbContext = dbContext;
        }

        /// <summary>
        /// Sets <see cref="TrackingEntity.CreatedAt"/> on added entities and <see cref="TrackingEntity.UpdatedAt"/>
        /// on added and modified entities (Unix time in milliseconds, UTC). <see cref="TrackingEntity.CreatedAt"/>
        /// is never overwritten on updates, even for detached entities attached with <c>Update</c>.
        /// </summary>
        protected virtual void UpdateTrackedEntities()
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var entry in _dbContext.ChangeTracker.Entries<TrackingEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.UpdatedAt = now;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        entry.Property(e => e.CreatedAt).IsModified = false;
                        break;
                }
            }
        }

        public virtual void SaveChanges()
        {
            UpdateTrackedEntities();

            _dbContext.SaveChanges();
        }

        public virtual async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTrackedEntities();

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
