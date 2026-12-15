using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using OrderManagement.Api.Authentication;
using OrderManagement.Api.Controllers;
using OrderManagement.Api.Extensions;
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Tests.Api;

public sealed class TechnicianAuthorizationTests
{
    [Fact]
    public async Task Delete_RequiresValidBearerTokenBeforeCallingService()
    {
        const string issuer = "test-issuer";
        const string audience = "test-audience";
        const string key = "a-test-signing-key-with-at-least-32-bytes";
        var id = Guid.NewGuid();
        var service = Substitute.For<ITechnicianService>();
        service.DeleteAsync(id, Arg.Any<CancellationToken>()).Returns(true);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = key,
            ["JwtSettings:ValidIssuer"] = issuer,
            ["JwtSettings:ValidAudience"] = audience
        });
        builder.Services.AddControllers().AddApplicationPart(typeof(TechniciansController).Assembly);
        builder.Services.AddSingleton(service);
        builder.Services.ConfigureJWTAuthentication(builder.Configuration);
        builder.Services.AddAuthorization();

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();

        var server = app.Services.GetRequiredService<IServer>();
        var address = Assert.Single(server.Features.Get<IServerAddressesFeature>()!.Addresses);
        using var client = new HttpClient { BaseAddress = new Uri(address) };
        var path = $"/api/technicians/{id}";

        using var anonymous = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        using var invalid = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        await service.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        var development = Substitute.For<IHostEnvironment>();
        development.EnvironmentName.Returns(Environments.Development);
        var token = DevelopmentTokenIssuer.CreateToken(builder.Configuration, development);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var authorized = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, authorized.StatusCode);
        await service.Received(1).DeleteAsync(id, Arg.Any<CancellationToken>());
    }
}
