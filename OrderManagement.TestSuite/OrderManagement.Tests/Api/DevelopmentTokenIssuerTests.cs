using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using OrderManagement.Api.Authentication;

namespace OrderManagement.Tests.Api;

public sealed class DevelopmentTokenIssuerTests
{
    private static IConfiguration Configuration(string? key = "a-test-signing-key-with-at-least-32-bytes", string? lifetime = "15") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = key,
            ["JwtSettings:ValidIssuer"] = "test-issuer",
            ["JwtSettings:ValidAudience"] = "test-audience",
            ["JwtSettings:TokenLifetimeInMinutes"] = lifetime
        }).Build();

    private static IHostEnvironment Environment(string name)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(name);
        return environment;
    }

    [Fact]
    public void CreateToken_UsesConfiguredClaimsAndLifetime()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(
            DevelopmentTokenIssuer.CreateToken(Configuration(), Environment(Environments.Development)));

        Assert.Equal("test-issuer", token.Issuer);
        Assert.Equal("test-audience", Assert.Single(token.Audiences));
        Assert.Equal("local-development", token.Subject);
        Assert.Equal(TimeSpan.FromMinutes(15), token.ValidTo - token.ValidFrom);
        Assert.Equal("HS256", token.Header.Alg);
    }

    [Fact]
    public void CreateToken_RejectsProductionEnvironment()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            DevelopmentTokenIssuer.CreateToken(Configuration(), Environment(Environments.Production)));
        Assert.Contains("Development environment", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("short")]
    [InlineData("<development-only-signing-key>")]
    public void CreateToken_RejectsMissingOrUnsafeKey(string? key)
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            DevelopmentTokenIssuer.CreateToken(Configuration(key), Environment(Environments.Development)));
        Assert.Contains("SecretKey", error.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1441")]
    public void CreateToken_RejectsInvalidLifetime(string lifetime)
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            DevelopmentTokenIssuer.CreateToken(Configuration(lifetime: lifetime), Environment(Environments.Development)));
        Assert.Contains("TokenLifetimeInMinutes", error.Message);
    }
}
