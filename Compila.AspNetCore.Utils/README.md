# Compila.AspNetCore.Utils

ASP.NET Core utilities for Compila projects. Builds on [Compila.Net.Utils](https://www.nuget.org/packages/Compila.Net.Utils) (entities, error details, error codes and paging).

## Service responses

Services return a `ServiceBaseResponse` and controllers map it to HTTP results.

- Success: `ServiceOkResponse`, `ServiceOkResponse<T>`, `ServiceCreatedResponse`, `ServiceCreatedResponse<T>`, `ServiceNoContentResponse`.
- Errors: `ServiceBadRequestResponse`, `ServiceBadRequestResponseWithErrorCode`, `ServiceNotFoundResponse`, `ServiceUnauthorizedResponse`, `ServiceForbiddenResponse`, `ServiceConflictResponse`, `ServiceInternalServerError`, `ServiceInternalServerErrorWithErrorCode`, `ServiceNotImplementedResponse`, `ServiceErrorResponse`, `ServiceErrorResponseWithErrorCode`.
- Ready-made authentication responses (`InvalidCredentialsResponse`, `DuplicatedEmailResponse`, `UserNotFoundResponse`, ...) using `AuthenticationErrorCodes` from Compila.Net.Utils.

```csharp
var response = await _service.GetProductAsync(id);

if (response.TryGetResult<ProductDto>(out var product))
    return Ok(product);

// or: response.GetResult<ProductDto>() — works with ServiceOkResponse<T> and ServiceCreatedResponse<T>
```

## Persistence (EF Core)

```csharp
public class ProductRepository(AppDbContext context) : RepositoryBase<Product>(context);

public class RepositoryManager(AppDbContext context) : BaseRepositoryManager(context), IRepositoryManager
{
    public ProductRepository Products { get; } = new(context);
}

repositoryManager.Products.Create(product);
await repositoryManager.SaveChangesAsync(cancellationToken);
```

- `RepositoryBase<T>`: `FindAll` / `FindByCondition` (no tracking by default), `Create`, `Update`, `Delete`. All members are virtual.
- `BaseRepositoryManager.SaveChanges` / `SaveChangesAsync` set `CreatedAt` and `UpdatedAt` (Unix ms, UTC) on `TrackingEntity` entities. `CreatedAt` is never overwritten on updates.
- `IQueryable<T>.ToPagedListAsync(pageNumber, pageSize, cancellationToken)` returns a `PagedList<T>` with metadata (`pageNumber` is 1-based; order the query first).

## Web

```csharp
builder.Services.AddControllers(options => options.Filters.Add<ValidateModelStateActionFilter>());

app.UseRequestBodyBuffering();               // request body can be read more than once
app.ConfigureSecretToXApiKeyTransformer();   // ?secret=... -> x-api-key header (before authentication)
```

- `ValidateModelStateActionFilter`: returns `400` with `{ "message": "Bad Request", "errors": [...] }` when the model state is invalid.
- `BaseController`: base class for API controllers.

## RabbitMQ

```csharp
await using var connection = await RabbitMQConnection.CreateAsync(new RabbitMQOptions { HostName = "localhost" });
var bus = new BaseRabbitMQEventBus(connection, new RabbitMQEventBusOptions { ExchangeName = "orders" });

await bus.PublishAsync(new OrderCreated("SO-1"));

public record OrderCreated(string OrderNumber) : BaseEvent;
```

Events are published as JSON (runtime type) with `content-type`, `message-id` (event id), `type` (event type name), timestamp and persistent delivery (configurable with `RabbitMQEventBusOptions.Persistent`).
