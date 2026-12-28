using PulseWatch.Application.Common;

namespace PulseWatch.UnitTests;

public sealed class ApiResponseTests
{
    [Fact]
    public void Ok_SetsSuccessAndData()
    {
        var response = ApiResponse<string>.Ok("ready");

        Assert.True(response.Success);
        Assert.Equal("ready", response.Data);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void Fail_SetsErrors()
    {
        var response = ApiResponse<string>.Fail("Validation failed", "Name is required.");

        Assert.False(response.Success);
        Assert.Equal("Validation failed", response.Message);
        Assert.Contains("Name is required.", response.Errors);
    }
}
