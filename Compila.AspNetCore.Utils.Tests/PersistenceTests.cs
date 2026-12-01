using Compila.AspNetCore.Utils.Infrastructure.Extensions;
using Compila.AspNetCore.Utils.Infrastructure.Persistence;
using Compila.Net.Utils.Entity;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Compila.AspNetCore.Utils.Tests;

public sealed class Product : TrackingEntity
{
	public string Name { get; set; } = "";
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
	public DbSet<Product> Products => Set<Product>();
}

public sealed class ProductRepository(DbContext dbContext) : RepositoryBase<Product>(dbContext);

public sealed class TestRepositoryManager(DbContext dbContext) : BaseRepositoryManager(dbContext)
{
	public ProductRepository Products { get; } = new(dbContext);
}

/// <summary>SQLite in-memory database shared by several contexts while the connection is open.</summary>
public sealed class SqliteDatabase : IDisposable
{
	private readonly SqliteConnection _connection = new("DataSource=:memory:");

	public SqliteDatabase()
	{
		_connection.Open();
		using var context = CreateContext();
		context.Database.EnsureCreated();
	}

	public TestDbContext CreateContext() =>
		new(new DbContextOptionsBuilder<TestDbContext>().UseSqlite(_connection).Options);

	public void Dispose() => _connection.Dispose();
}

public class PersistenceTests : IDisposable
{
	private readonly SqliteDatabase _database = new();

	public void Dispose()
	{
		_database.Dispose();
		GC.SuppressFinalize(this);
	}

	[Fact]
	public void SaveChanges_PersistsSynchronously_AndSetsTimestamps()
	{
		var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

		using (var context = _database.CreateContext())
		{
			var manager = new TestRepositoryManager(context);
			manager.Products.Create(new Product { Name = "Sandia" });
			manager.SaveChanges();
		}

		using var check = _database.CreateContext();
		var product = Assert.Single(check.Products);
		Assert.True(product.CreatedAt >= before);
		Assert.Equal(product.CreatedAt, product.UpdatedAt);
	}

	[Fact]
	public async Task SaveChangesAsync_UpdateOfDetachedEntity_KeepsCreatedAt()
	{
		var product = new Product { Name = "Sandia" };
		using (var context = _database.CreateContext())
		{
			var manager = new TestRepositoryManager(context);
			manager.Products.Create(product);
			await manager.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		var createdAt = product.CreatedAt;

		using (var context = _database.CreateContext())
		{
			var manager = new TestRepositoryManager(context);
			// Detached entity coming from a DTO, without CreatedAt
			manager.Products.Update(new Product { Id = product.Id, Name = "Melon" });
			await manager.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		using var check = _database.CreateContext();
		var stored = Assert.Single(check.Products);
		Assert.Equal("Melon", stored.Name);
		Assert.Equal(createdAt, stored.CreatedAt);
		Assert.True(stored.UpdatedAt >= createdAt);
	}

	[Fact]
	public async Task FindByCondition_TracksOnlyWhenRequested()
	{
		using (var context = _database.CreateContext())
		{
			context.Products.AddRange(new Product { Name = "A" }, new Product { Name = "B" });
			await context.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		using var readContext = _database.CreateContext();
		var repository = new ProductRepository(readContext);

		var untracked = await repository.FindByCondition(p => p.Name == "A").ToListAsync(TestContext.Current.CancellationToken);
		Assert.Single(untracked);
		Assert.Empty(readContext.ChangeTracker.Entries());

		var tracked = await repository.FindByCondition(p => p.Name == "A", trackChanges: true).ToListAsync(TestContext.Current.CancellationToken);
		Assert.Single(tracked);
		Assert.Single(readContext.ChangeTracker.Entries());

		Assert.Equal(2, await repository.FindAll().CountAsync(TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task ToPagedListAsync_ReturnsPageAndMetadata()
	{
		using (var context = _database.CreateContext())
		{
			context.Products.AddRange(Enumerable.Range(1, 5).Select(i => new Product { Name = $"P{i}" }));
			await context.SaveChangesAsync(TestContext.Current.CancellationToken);
		}

		using var readContext = _database.CreateContext();
		var page = await readContext.Products.OrderBy(p => p.Name).ToPagedListAsync(2, 2, TestContext.Current.CancellationToken);

		Assert.Equal(["P3", "P4"], page.Select(p => p.Name));
		Assert.Equal(5, page.Metadata.TotalCount);
		Assert.Equal(3, page.Metadata.TotalPages);
		Assert.Equal(2, page.Metadata.CurrentPage);
	}

	[Theory]
	[InlineData(0, 10)]
	[InlineData(1, 0)]
	public async Task ToPagedListAsync_InvalidPaging_Throws(int pageNumber, int pageSize)
	{
		using var context = _database.CreateContext();
		await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => context.Products.ToPagedListAsync(pageNumber, pageSize, TestContext.Current.CancellationToken));
	}
}
