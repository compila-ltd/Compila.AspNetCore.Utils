namespace Compila.AspNetCore.Utils.Application.ServiceResponses
{
    /// <summary>
    /// A successful service response that carries a result.
    /// </summary>
    public interface IServiceResultResponse<out TResult>
    {
        TResult Result { get; }
    }

    public class ServiceOkResponse<TResult> : ServiceBaseResponse, IServiceResultResponse<TResult>
    {
        public TResult Result { get; set; }

        public ServiceOkResponse(TResult result) : base(true) => Result = result;
    }

    public class ServiceOkResponse : ServiceBaseResponse
    {
        public ServiceOkResponse() : base(true) { }
    }

    public class ServiceCreatedResponse : ServiceBaseResponse
    {
        public ServiceCreatedResponse() : base(true) { }
    }

    public class ServiceCreatedResponse<TResult> : ServiceBaseResponse, IServiceResultResponse<TResult>
    {
        public TResult Result { get; set; }
        public ServiceCreatedResponse(TResult result) : base(true) => Result = result;
    }

    public class ServiceNoContentResponse : ServiceBaseResponse
    {
        public ServiceNoContentResponse() : base(true) { }
    }
}
