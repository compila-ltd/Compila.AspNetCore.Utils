using Compila.Net.Utils.Http.RequestsParameters;

using Microsoft.EntityFrameworkCore;

namespace Compila.AspNetCore.Utils.Infrastructure.Extensions
{
    public static class EfCorePagedListExtensions
    {
        /// <summary>
        /// Pages an EF Core query asynchronously (one COUNT query plus one page query).
        /// <paramref name="pageNumber"/> is 1-based. Order the query before paging to get stable pages.
        /// </summary>
        public static Task<PagedList<T>> ToPagedListAsync<T>(
            this IQueryable<T> source,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

            return PagedList<T>.ToPagedListAsync(
                source,
                pageNumber,
                pageSize,
                q => q.CountAsync(cancellationToken),
                q => q.ToListAsync(cancellationToken)
            );
        }
    }
}
