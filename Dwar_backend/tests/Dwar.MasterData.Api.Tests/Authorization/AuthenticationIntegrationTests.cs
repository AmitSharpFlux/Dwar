using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Dwar.MasterData.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Dwar.MasterData.Api.Tests.Authorization;

public sealed class AuthenticationIntegrationTests : IClassFixture<WebApplicationFactory<MasterDataApiAssemblyMarker>>
{
    private readonly WebApplicationFactory<MasterDataApiAssemblyMarker> factory;

    public AuthenticationIntegrationTests(WebApplicationFactory<MasterDataApiAssemblyMarker> factory) =>
        this.factory = factory.WithWebHostBuilder(builder =>
            builder
                .UseSetting("ConnectionStrings:Default", "Host=localhost;Database=dwar_test_unused")
                .UseSetting("Jwt:SigningKey", "integration-test-signing-key-that-is-at-least-32-bytes")
                .ConfigureLogging(logging => logging.ClearProviders())
        );

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsStandardized401()
    {
        var response = await factory.CreateClient().GetAsync("/api/departments");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertFailureEnvelope(response, "Authentication is required.");
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutRequiredPermission_ReturnsStandardized403()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateTokenWithoutPermissions());
        var response = await client.GetAsync("/api/departments");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertFailureEnvelope(response, "Access is forbidden.");
    }

    private string CreateTokenWithoutPermissions()
    {
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!)),
            SecurityAlgorithms.HmacSha256
        );
        return new JwtSecurityTokenHandler().WriteToken(
            new JwtSecurityToken(
                configuration["Jwt:Issuer"],
                configuration["Jwt:Audience"],
                [new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
                expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: credentials
            )
        );
    }

    private static async Task AssertFailureEnvelope(HttpResponseMessage response, string message)
    {
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("data").ValueKind);
        Assert.Equal(message, json.GetProperty("message").GetString());
    }
}
