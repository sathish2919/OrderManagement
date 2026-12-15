using Microsoft.EntityFrameworkCore;
using OrderManagement.Api.Extensions;
using OrderManagement.Infrastructure.Persistence;
using Scalar.AspNetCore;

var testConnection = args.Contains("--test-connection", StringComparer.OrdinalIgnoreCase);
var applicationArgs = args.Where(arg => !string.Equals(arg, "--test-connection", StringComparison.OrdinalIgnoreCase)).ToArray();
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors(ServiceExtensions.CorsPolicy);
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
        await DatabaseSeeder.SeedAsync(dbContext, ct);
    });

app.Run();
