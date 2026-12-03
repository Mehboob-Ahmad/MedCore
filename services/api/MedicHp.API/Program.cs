using FluentValidation.AspNetCore;
using MedicHp.API.Middlewares;
using MedicHp.Application;
using MedicHp.Infrastructure;
using MedicHp.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Serilog;
using System.Text;

// Load .env file
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Ensure DATABASE_URL from .env overrides DefaultConnection
var dbUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
if (!string.IsNullOrEmpty(dbUrl))
{
    builder.Configuration["ConnectionStrings:DefaultConnection"] = dbUrl;
}

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add Dependency Injection Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);

// Add API Configuration
builder.Services.AddMemoryCache();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Return validation failures in the same { success, message } shape the web & mobile clients expect
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Invalid request.";

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
            {
                success = false,
                message = firstError,
                errorCode = "VALIDATION_ERROR"
            });
        };
    });
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Performance Optimization
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Security: Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<Microsoft.AspNetCore.Http.HttpContext, string>(httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? httpContext.Request.Headers.Host.ToString(),
            factory: partition => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 100,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));

    // Strict policy for Auth & public registration endpoints (brute-force defense)
    options.AddPolicy("AuthLimiter", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown_client",
            factory: partition => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 15,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var jwtSecret = builder.Configuration["JwtSettings:Secret"] ?? string.Empty;
if (builder.Environment.IsProduction() && Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    throw new InvalidOperationException("JwtSettings:Secret must be configured with at least 32 bytes in production.");
}

// Add JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
    };
    
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // Support SignalR query token when negotiating WebSockets
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
            {
                context.Token = accessToken;
                return Task.CompletedTask;
            }

            // Fallback to HttpOnly session cookie when Authorization Bearer header is omitted
            if (string.IsNullOrEmpty(context.Token) &&
                string.IsNullOrEmpty(context.Request.Headers.Authorization) &&
                context.Request.Cookies.TryGetValue("medichp_access_token", out var cookieToken) &&
                !string.IsNullOrWhiteSpace(cookieToken))
            {
                context.Token = cookieToken;
            }

            return Task.CompletedTask;
        },
        OnTokenValidated = async context =>
        {
            var userIdStr = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdStr, out var userId))
            {
                var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                var cacheKey = $"user_status_{userId}";
                if (!cache.TryGetValue(cacheKey, out MedicHp.Domain.Enums.AccountStatus status))
                {
                    var dbContext = context.HttpContext.RequestServices.GetRequiredService<MedicHp.Persistence.ApplicationDbContext>();
                    var userStatus = await dbContext.Users
                        .AsNoTracking()
                        .Where(u => u.Id == userId)
                        .Select(u => (MedicHp.Domain.Enums.AccountStatus?)u.AccountStatus)
                        .FirstOrDefaultAsync();

                    if (!userStatus.HasValue)
                    {
                        context.Fail("Your account has been frozen. Please contact MedicHp administration.");
                        return;
                    }

                    status = userStatus.Value;
                    cache.Set(cacheKey, status, TimeSpan.FromSeconds(60));
                }

                if (status != MedicHp.Domain.Enums.AccountStatus.Active)
                {
                    context.Fail("Your account has been frozen. Please contact MedicHp administration.");
                }
            }
        }
    };
});

// Rate Limiting & CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("ProductionCors", policy => 
        policy.SetIsOriginAllowed(origin => 
                  origin.EndsWith(".medichp.com") || 
                  origin == "https://medichp.com" ||
                  origin.EndsWith(".medichp.co") || 
                  origin == "https://medichp.co" ||
                  origin.EndsWith(".vercel.app"))
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
              
    options.AddPolicy("DevCors", policy =>
        policy.SetIsOriginAllowed(origin =>
                  origin.StartsWith("http://localhost:", StringComparison.OrdinalIgnoreCase) ||
                  origin.StartsWith("https://localhost:", StringComparison.OrdinalIgnoreCase) ||
                  origin.StartsWith("http://127.0.0.1:", StringComparison.OrdinalIgnoreCase) ||
                  origin.StartsWith("https://127.0.0.1:", StringComparison.OrdinalIgnoreCase))
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<MedicHp.Persistence.ApplicationDbContext>();
    
    // Apply pending migrations automatically
    await context.Database.MigrateAsync();
    
    // Seed data
    await MedicHp.Persistence.DatabaseSeeder.SeedAsync(context);
}

app.UseMiddleware<ExceptionMiddleware>();

// Configure the HTTP request pipeline.
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("DevCors");
}
else
{
    app.UseHsts();
    app.UseCors("ProductionCors");
}

app.UseResponseCompression();
app.UseRateLimiter();

// Security Headers Middleware
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Content-Security-Policy", "default-src 'self';");
    await next();
});

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapHub<MedicHp.API.Hubs.ChatHub>("/hubs/chat");

app.Run();
