using Microsoft.EntityFrameworkCore;
using OrderManagement.Api.Authentication;
using OrderManagement.Api.Extensions;
using OrderManagement.Infrastructure.Persistence;
using Scalar.AspNetCore;

var testConnection = args.Contains("--test-connection", StringComparer.OrdinalIgnoreCase);
var createDevToken = args.Contains("--create-dev-token", StringComparer.OrdinalIgnoreCase);
if (testConnection && createDevToken)
    throw new ArgumentException("--test-connection and --create-dev-token cannot be used together.");

var roleArgIndex = Array.FindIndex(args, arg =>
    string.Equals(arg, "--role", StringComparison.OrdinalIgnoreCase));

var devRole = roleArgIndex >= 0 && roleArgIndex + 1 < args.Length
    ? args[roleArgIndex + 1]
    : "Admin";

var applicationArgs = args.Where((arg, index) =>
    !string.Equals(arg, "--test-connection", StringComparison.OrdinalIgnoreCase) &&
    !string.Equals(arg, "--create-dev-token", StringComparison.OrdinalIgnoreCase) &&
    index != roleArgIndex &&
    index != roleArgIndex + 1).ToArray();

var builder = WebApplication.CreateBuilder(applicationArgs);

// Encapsulate service configuration in an extension method for better organization and maintainability.
builder.Services.ConfigureApiServices(builder.Configuration);

var app = builder.Build();

if (testConnection)
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.OpenConnectionAsync();
        await dbContext.Database.CloseConnectionAsync();
        app.Logger.LogInformation("Database connection succeeded.");
    }

    await app.DisposeAsync();
    return;
}



// Generate a short-lived JWT for local development, then exit without starting the API.
if (createDevToken)
{
    //Follow the below steps to generate a short-lived JWT for local development, then exit without starting the API.

    //Step 1:
    //dotnet user-secrets init --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj

    //Step 2:
    //$bytes = New-Object byte[] 32
    //$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    //try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    //dotnet user-secrets set "JwtSettings:SecretKey" ([Convert]::ToBase64String($bytes)) --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj

    //Step 3:
    //dotnet run --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj --launch-profile https -- --create-dev-token

    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("--create-dev-token can only be used in the Development environment.");

    Console.WriteLine(DevelopmentTokenIssuer.CreateToken(builder.Configuration, builder.Environment, devRole));

    await app.DisposeAsync();
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseOutputCache();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors(ServiceExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
await DatabaseInitialization.InitializeOnceAsync(
    connectionString,
    Path.Combine(app.Environment.ContentRootPath, ".database-initialization"),
    async ct =>
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(ct);
    });

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseSeeder.SeedAsync(dbContext);
}

app.Run();
