using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;

namespace Compila.AspNetCore.Utils.Middlewares
{
	public static class SecretToXApiKeyTransformerMiddleware
	{
		public const string SecretQueryParameter = "secret";
		public const string ApiKeyHeader = "x-api-key";

		/// <summary>
		/// Copies the <c>secret</c> query string parameter to the <c>x-api-key</c> header.
		/// If the request already has an <c>x-api-key</c> header, the request is forbidden and the pipeline is short-circuited.
		/// Register it before authentication.
		/// </summary>
		public static IApplicationBuilder ConfigureSecretToXApiKeyTransformer(this IApplicationBuilder app)
		{
			ArgumentNullException.ThrowIfNull(app);

			return app.Use(async (context, next) =>
			{
				if (context.Request.Query.TryGetValue(SecretQueryParameter, out var token)
					&& !context.Request.Headers.TryAdd(ApiKeyHeader, token))
				{
					await context.ForbidAsync();
					return;
				}

				await next(context);
			});
		}
	}
}
