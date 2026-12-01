using Compila.AspNetCore.Utils.Application.ServiceResponses;
using Compila.AspNetCore.Utils.Application.ServiceResponses.Concrete.Authentication;
using Compila.Net.Utils.Errors.ErrorCodes.Authentication;

namespace Compila.AspNetCore.Utils.Tests;

public class ServiceResponsesTests
{
	[Fact]
	public void GetResult_OkAndCreatedResponses_ReturnResult()
	{
		Assert.Equal(42, new ServiceOkResponse<int>(42).GetResult<int>());
		Assert.Equal("id", new ServiceCreatedResponse<string>("id").GetResult<string>());
	}

	[Fact]
	public void GetResult_BaseResultType_ReturnsResult()
	{
		ServiceBaseResponse response = new ServiceOkResponse<string>("value");

		Assert.Equal("value", response.GetResult<object>());
	}

	[Fact]
	public void GetResult_WrongResponse_ThrowsWithTypeNames()
	{
		ServiceBaseResponse response = new ServiceNotFoundResponse("missing");

		var exception = Assert.Throws<InvalidOperationException>(() => response.GetResult<int>());
		Assert.Contains(nameof(ServiceNotFoundResponse), exception.Message);
		Assert.Contains(nameof(Int32), exception.Message);
	}

	[Fact]
	public void TryGetResult_ReturnsFalseForErrors()
	{
		Assert.True(new ServiceOkResponse<int>(7).TryGetResult<int>(out var result));
		Assert.Equal(7, result);
		Assert.False(new ServiceBadRequestResponse("bad").TryGetResult<int>(out _));
	}

	[Fact]
	public void Responses_SetSuccessFlag()
	{
		Assert.True(new ServiceOkResponse().Success);
		Assert.True(new ServiceNoContentResponse().Success);
		Assert.False(new ServiceConflictResponse("conflict").Success);
		Assert.False(new ServiceInternalServerError("error").Success);
	}

	[Fact]
	public void AuthenticationResponses_UseErrorCodesFromNetUtils()
	{
		var response = new InvalidCredentialsResponse();

		Assert.False(response.Success);
		Assert.Equal(400, response.ErrorDetails.StatusCode);
		Assert.Equal(AuthenticationErrorCodes.InvalidCredentials, response.ErrorDetails.ErrorCode);
		Assert.Equal(response.ErrorDetails.Message, response.Message);

		var duplicated = new DuplicatedEmailResponse("a@b.c");
		Assert.Equal(AuthenticationErrorCodes.DuplicatedEmail, duplicated.ErrorDetails.ErrorCode);
		Assert.Contains("a@b.c", duplicated.Message);
	}
}
