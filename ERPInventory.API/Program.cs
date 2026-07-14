using ERPInventory.Api.Extension;
using ERPInventory.Api.Middleware;
using ERPInventory.API.Hubs;
using ERPInventory.API.Realtime;
using ERPInventory.Application;
using ERPInventory.Application.Abstraction.Persistence;
using ERPInventory.Application.Abstraction.Realtime;
using ERPInventory.Application.Services.Token;
using ERPInventory.Infrastructure.Data;
using ERPInventory.Infrastructure.Seeder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Linq.Dynamic.Core;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) =>
{
    config.ReadFrom.Configuration(context.Configuration);
});

// ---- Kestrel hardening ----
builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 10 * 1024 * 1024;
    o.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(75);
    o.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});

// ---- Services ----
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();

builder.Services.AddTransient<ITokenService, TokenService>();

builder.Services.AddTransient<HandleExceptionMiddleware>();

builder.Services.AddHttpClient();



// DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(
        connectionString,
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
        });

    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});
builder.Services.AddScoped<IAppDbContext>(provider =>
    provider.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IInventoryRealtimeNotifier, SignalRInventoryRealtimeNotifier>();

//MediatR
builder.Services.AddMediatR(s =>
{
    s.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies());
});
builder.Services.AddApplicationValidation();

builder.Services.AddSingleton(new ParsingConfig());


// ---- Authentication / Authorization ----
var isDev = builder.Environment.IsDevelopment();
builder.Services.AddSwaggerService()
                .AddJwtService(builder.Configuration, requireHttpsMetadata: !isDev);

// ---- CORS ----
const string FrontendCors = "FrontendCors";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCors, p =>
    {
        if (allowedOrigins.Length > 0)
        {
            p.WithOrigins(allowedOrigins)
             .AllowAnyHeader()
             .AllowAnyMethod()
             .AllowCredentials();

            return;
        }

        if (builder.Environment.IsDevelopment())
        {
            p.AllowAnyOrigin()
             .AllowAnyHeader()
             .AllowAnyMethod();
        }
    });
});

// ---- Rate Limiting ----
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var ip = ctx.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
        return RateLimitPartition.GetTokenBucketLimiter(ip, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = 300,
            TokensPerPeriod = 100,
            ReplenishmentPeriod = TimeSpan.FromSeconds(10),
            AutoReplenishment = true,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        });
    });

    options.AddPolicy("Tight", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromSeconds(10),
                QueueLimit = 0
            }));
});

var app = builder.Build();


// ---- Seeder ----
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        var db = services.GetRequiredService<AppDbContext>();

        if (builder.Configuration.GetValue("Database:ApplyMigrations", true))
        {
            var pending = await db.Database.GetPendingMigrationsAsync();
            if (pending.Any())
            {
                logger.LogInformation("Applying {Count} pending migrations...", pending.Count());
                await db.Database.MigrateAsync();
                logger.LogInformation("Migrations applied.");
            }
            else
            {
                logger.LogInformation("No pending migrations.");
            }
        }
        await Seeder.SeedData(services);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
        throw;
    }
}

// ---- Exception handling ----
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.Map("/error", (HttpContext ctx) =>
    {
        var feat = ctx.Features.Get<IExceptionHandlerFeature>();
        return Results.Problem(title: "Unexpected error", statusCode: 500);
    }).ExcludeFromDescription();
}

if (!isDev)
{
    app.UseHsts();
}


app.UseMiddleware<HandleExceptionMiddleware>();

if (builder.Configuration.GetValue("Https:UseRedirection", false))
{
    app.UseHttpsRedirection();
}

// ---- Security Headers ----
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    await next();
});

// ---- Static Files ----
app.UseStaticFiles();

// ---- Swagger ----
var swaggerEnabled = app.Environment.IsDevelopment() ||
                     builder.Configuration.GetValue("Swagger:Enabled", false);

if (swaggerEnabled)
{
    app.UseSwagger();

    app.UseSwaggerUI(s =>
    {
        s.RoutePrefix = "swagger";

        s.SwaggerEndpoint("/swagger/v1/swagger.json", "All");
        s.SwaggerEndpoint("/swagger/dashboard/swagger.json", "Dashboard");
        s.SwaggerEndpoint("/swagger/other/swagger.json", "Other");

        s.DocExpansion(DocExpansion.List);
        s.DisplayRequestDuration();
        s.EnableTryItOutByDefault();
        s.DocumentTitle = "ERPInventory App API Documentation";
        s.InjectJavascript("/swagger/swagger-login.js");
        s.InjectStylesheet("/swagger/SwaggerDark.css", "");
    });
}

// ---- Rate Limiting ----
app.UseRateLimiter();

// ---- CORS ----
app.UseCors(FrontendCors);

// ---- Auth ----
app.UseAuthentication();
app.UseAuthorization();

app.UseSerilogRequestLogging();

// Health check
app.MapHealthChecks("/health").AllowAnonymous();

// rate limiter
app.MapControllers()
   .RequireRateLimiting("Tight");
app.MapHub<InventoryHub>("/hubs/inventory");

app.Run();
