using System.Text.Json;
using IdentityResponse = Dwar.Identity.Api.Common.ApiResponse<object>;
using MasterDataResponse = Dwar.MasterData.Api.Common.ApiResponse<object>;

namespace Dwar.MasterData.Api.Tests;

public sealed class ApiResponseConsistencyTests
{
    [Fact]
    public void FailureEnvelopes_HaveTheSameJsonShapeAndValues()
    {
        var errors = new List<string> { "Detail" };
        var identity = JsonSerializer.SerializeToElement(IdentityResponse.Fail("Failure", errors));
        var masterData = JsonSerializer.SerializeToElement(MasterDataResponse.Fail("Failure", errors));

        Assert.Equal(identity.ToString(), masterData.ToString());
        Assert.False(masterData.GetProperty("Success").GetBoolean());
        Assert.Equal(JsonValueKind.Null, masterData.GetProperty("Data").ValueKind);
        Assert.Equal("Failure", masterData.GetProperty("Message").GetString());
        Assert.Equal("Detail", masterData.GetProperty("Errors")[0].GetString());
    }

    [Fact]
    public void SuccessEnvelopes_HaveTheSameJsonShapeAndValues()
    {
        var data = new { id = 1 };
        var identity = JsonSerializer.SerializeToElement(IdentityResponse.Ok(data, "OK"));
        var masterData = JsonSerializer.SerializeToElement(MasterDataResponse.Ok(data, "OK"));

        Assert.Equal(identity.ToString(), masterData.ToString());
        Assert.True(masterData.GetProperty("Success").GetBoolean());
    }
}
