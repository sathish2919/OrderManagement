using Microsoft.AspNetCore.Authentication.JwtBearer;
using OrderManagement.Api.Middleware;
using OrderManagement.Application;
using OrderManagement.Infrastructure;

namespace OrderManagement.Api.Extensions
{
    public static class ServiceExtensions
    {
        public const string CorsPolicy = "CorsPolicy";
        public static IServiceCollection AddCors(this IServiceCollection services, IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            services.AddCors(options =>
            {
                options.AddPolicy(CorsPolicy, builder =>
                {
                    builder.WithOrigins(allowedOrigins)
                           .AllowAnyHeader()
                           .AllowAnyMethod();
                });
            });
            return services;
        }

        public static IServiceCollection ConfigureApiServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddControllers();
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddProblemDetails();
            services.AddOpenApi();
            services.ConfigureJWTAuthentication(configuration);
            services.AddAuthorization();
            services.AddCors(configuration);
            //services.ConfigureOutputCache();
            services.AddHybridCache();
            services.AddApplication();
            services.AddInfrastructure(configuration);
            return services;
        }

        public static void ConfigureJWTAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSettings = configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings.GetValue<string>("SecretKey") ?? throw new InvalidOperationException("JwtSettings:SecretKey is required.");
            var issuer = jwtSettings.GetValue<string>("ValidIssuer") ?? throw new InvalidOperationException("JwtSettings:ValidIssuer is required.");
            var audience = jwtSettings.GetValue<string>("ValidAudience") ?? throw new InvalidOperationException("JwtSettings:ValidAudience is required.");
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = issuer,
                    ValidAudience = audience,
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secretKey))
                };
            });
        }

        public const string TechniciansCachePolicy = "TechniciansCachePolicy";
        public const string TechniciansCacheTag = "technicians";
        public static void ConfigureOutputCache(this IServiceCollection services)
        {
            services.AddOutputCache(options =>
            {
                options.AddPolicy(TechniciansCachePolicy, builder => builder

                    .Expire(TimeSpan.FromSeconds(30))
                    .SetVaryByHeader("Accept")
                    .Tag(TechniciansCacheTag)
                );
            });
        }
    }
}
