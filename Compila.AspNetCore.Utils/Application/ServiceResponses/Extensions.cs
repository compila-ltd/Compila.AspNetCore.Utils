using System.Diagnostics.CodeAnalysis;

namespace Compila.AspNetCore.Utils.Application.ServiceResponses
{
    public static class ServiceBaseResponseExtensions
    {
        /// <summary>
        /// Gets the result of a <see cref="ServiceOkResponse{TResult}"/> or <see cref="ServiceCreatedResponse{TResult}"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The response does not carry a result of type <typeparamref name="TResultType"/>.</exception>
        public static TResultType GetResult<TResultType>(this ServiceBaseResponse response)
        {
            ArgumentNullException.ThrowIfNull(response);

            if (response is IServiceResultResponse<TResultType> resultResponse)
            {
                return resultResponse.Result;
            }

            throw new InvalidOperationException(
                $"Response of type {response.GetType().Name} does not carry a result of type {typeof(TResultType).Name}.");
        }

        /// <summary>
        /// Tries to get the result of a <see cref="ServiceOkResponse{TResult}"/> or <see cref="ServiceCreatedResponse{TResult}"/>.
        /// </summary>
        public static bool TryGetResult<TResultType>(this ServiceBaseResponse response, [MaybeNullWhen(false)] out TResultType result)
        {
            if (response is IServiceResultResponse<TResultType> resultResponse)
            {
                result = resultResponse.Result;
                return true;
            }

            result = default;
            return false;
        }
    }
}
