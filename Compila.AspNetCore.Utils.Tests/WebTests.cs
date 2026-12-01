using System.Security.Claims;

using Compila.AspNetCore.Utils.ActionFilters;
using Compila.AspNetCore.Utils.Middlewares;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Compila.AspNetCore.Utils.Tests;

public class WebTests
{
	private sealed class FakeAuthenticationService : IAuthenticationService
	{
		public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
		public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
		public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
		public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

		public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
		{
			context.Response.StatusCode = StatusCodes.Status403Forbidden;
			return Task.CompletedTask;
		}
	}

	private static (RequestDelegate Pipeline, Func<bool> NextCalled) BuildPipeline(Action<IApplicationBuilder> configure)
	{
		var services = new ServiceCollection()
			.AddSingleton<IAuthenticationService, FakeAuthenticationService>()
			.BuildServiceProvider();

		var app = new ApplicationBuilder(services);
		configure(app);

		var nextCalled = false;
		app.Run(_ =>
		{
			nextCalled = true;
			return Task.CompletedTask;
		});

		return (app.Build(), () => nextCalled);
	}

	private static DefaultHttpContext CreateContext(string queryString)
	{
		var context = new DefaultHttpContext
		{
			RequestServices = new ServiceCollection()
				.AddSingleton<IAuthenticationService, FakeAuthenticationService>()
				.BuildServiceProvider()
		};
		context.Request.QueryString = new QueryString(queryString);
		return context;
	}

	[Fact]
	public async Task SecretToXApiKey_CopiesSecretToHeader()
	{
		var (pipeline, nextCalled) = BuildPipeline(app => app.ConfigureSecretToXApiKeyTransformer());
		var context = CreateContext("?secret=abc");

		await pipeline(context);

		Assert.True(nextCalled());
		Assert.Equal("abc", context.Request.Headers[SecretToXApiKeyTransformerMiddleware.ApiKeyHeader]);
	}

	[Fact]
	public async Task SecretToXApiKey_HeaderAlreadyPresent_ForbidsAndStopsPipeline()
	{
		var (pipeline, nextCalled) = BuildPipeline(app => app.ConfigureSecretToXApiKeyTransformer());
		var context = CreateContext("?secret=abc");
		context.Request.Headers[SecretToXApiKeyTransformerMiddleware.ApiKeyHeader] = "other";

		await pipeline(context);

		Assert.False(nextCalled());
		Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
	}

	[Fact]
	public async Task SecretToXApiKey_NoSecret_PassesThrough()
	{
		var (pipeline, nextCalled) = BuildPipeline(app => app.ConfigureSecretToXApiKeyTransformer());
		var context = CreateContext("");

		await pipeline(context);

		Assert.True(nextCalled());
		Assert.False(context.Request.Headers.ContainsKey(SecretToXApiKeyTransformerMiddleware.ApiKeyHeader));
	}

	[Fact]
	public async Task RequestBodyBuffering_MakesBodySeekable()
	{
		var (pipeline, nextCalled) = BuildPipeline(app => app.UseRequestBodyBuffering());
		var context = CreateContext("");
		context.Request.Body = new NonSeekableStream("payload"u8.ToArray());

		await pipeline(context);

		Assert.True(nextCalled());
		Assert.True(context.Request.Body.CanSeek);
	}

	[Fact]
	public async Task ValidateModelState_InvalidModel_Returns400WithErrors()
	{
		var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
		actionContext.ModelState.AddModelError("Name", "Name is required.");
		var context = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), controller: new object());
		var nextCalled = false;

		await new ValidateModelStateActionFilter().OnActionExecutionAsync(context, () =>
		{
			nextCalled = true;
			return Task.FromResult<ActionExecutedContext>(null!);
		});

		Assert.False(nextCalled);
		var result = Assert.IsType<JsonResult>(context.Result);
		Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
		var message = Assert.IsType<ActionFilterMessage>(result.Value);
		Assert.Equal(["Name is required."], message.Errors!);
	}

	[Fact]
	public async Task ValidateModelState_ValidModel_CallsNext()
	{
		var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
		var context = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), controller: new object());
		var nextCalled = false;

		await new ValidateModelStateActionFilter().OnActionExecutionAsync(context, () =>
		{
			nextCalled = true;
			return Task.FromResult<ActionExecutedContext>(null!);
		});

		Assert.True(nextCalled);
		Assert.Null(context.Result);
	}

	private sealed class NonSeekableStream(byte[] buffer) : MemoryStream(buffer)
	{
		public override bool CanSeek => false;
	}
}
