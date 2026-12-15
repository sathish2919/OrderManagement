using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace OrderManagement.Api.Authentication;

public static class DevelopmentTokenIssuer
{
    public static string CreateToken(
        IConfiguration configuration,
        IHostEnvironment environment,
        string role = "Admin")
    {
        if (!environment.IsDevelopment())
            throw new InvalidOperationException("Development tokens can only be created in the Development environment.");

        var jwtSettings = configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured.");
        var issuer = jwtSettings["ValidIssuer"]
            ?? throw new InvalidOperationException("JwtSettings:ValidIssuer is not configured.");
        var audience = jwtSettings["ValidAudience"]
            ?? throw new InvalidOperationException("JwtSettings:ValidAudience is not configured.");

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "dev-user"),
            new(JwtRegisteredClaimNames.Name, "Local Developer"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrWhiteSpace(role))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
