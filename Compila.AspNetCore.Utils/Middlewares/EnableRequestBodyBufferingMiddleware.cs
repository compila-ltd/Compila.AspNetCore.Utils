using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Compila.AspNetCore.Utils.Middlewares
{
	/// <summary>
	/// Enables request body buffering so the body can be read more than once (e.g. for logging or signature checks).
	/// </summary>
	public class EnableRequestBodyBufferingMiddleware
	{
		private readonly RequestDelegate _next;

		public EnableRequestBodyBufferingMiddleware(RequestDelegate next) =>
			_next = next;

		public async Task InvokeAsync(HttpContext context)
		{
			context.Request.EnableBuffering();

			await _next(context);
		}
	}

	public static class EnableRequestBodyBufferingMiddlewareExtensions
	{
		public static IApplicationBuilder UseRequestBodyBuffering(this IApplicationBuilder app)
		{
			ArgumentNullException.ThrowIfNull(app);
			return app.UseMiddleware<EnableRequestBodyBufferingMiddleware>();
		}
	}
}
