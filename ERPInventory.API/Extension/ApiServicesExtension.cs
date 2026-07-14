using ERPInventory.API.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace ERPInventory.Api.Extension;

public static class ApiServicesExtension
{
    public static IServiceCollection AddSwaggerService(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "ERPInventory API (All)",
                Version = "v1"
            });

            c.SwaggerDoc("dashboard", new OpenApiInfo
            {
                Title = "ERPInventory Dashboard API",
                Version = "v1"
            });

            c.SwaggerDoc("other", new OpenApiInfo
            {
                Title = "ERPInventory Other API",
                Version = "v1"
            });

            c.DocInclusionPredicate((documentName, apiDescription) =>
            {
                if (documentName == "v1")
                    return true;

                var relativePath = apiDescription.RelativePath ?? string.Empty;
                var isDashboardEndpoint = relativePath.StartsWith("api/Dashboard", StringComparison.OrdinalIgnoreCase);

                return documentName switch
                {
                    "dashboard" => isDashboardEndpoint,
                    "other" => !isDashboardEndpoint,
                    _ => false
                };
            });

            c.OperationFilter<SwaggerOperationDescriptionFilter>();

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Enter JWT Bearer token **_only_**",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "bearer"
            });
            c.CustomSchemaIds(t =>
            {
                static string Clean(string s) => s.Replace("+", ".");

                if (!t.IsGenericType)
                    return Clean(t.FullName!);

                var def = Clean(t.GetGenericTypeDefinition().FullName!);
                var args = string.Join("_", t.GetGenericArguments().Select(a => Clean(a.FullName!)));

                return $"{def}__{args}";
            });


            c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return services;
    }

    public static IServiceCollection AddJwtService(this IServiceCollection services, IConfiguration config, bool requireHttpsMetadata)
    {
        var jwtKeyB64 = config["JWT:Key"] ?? throw new InvalidOperationException("JWT:Key is missing");
        var issuer = config["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer is missing");
        var audience = config["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience is missing");

        byte[] keyBytes;
        try { keyBytes = Convert.FromBase64String(jwtKeyB64); }
        catch { keyBytes = Encoding.UTF8.GetBytes(jwtKeyB64); }

        if (Encoding.UTF8.GetByteCount(jwtKeyB64) < 32)
            throw new InvalidOperationException("JWT:Key must be at least 256 bits (32 bytes).");

        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            options.SaveToken = false;
            options.RequireHttpsMetadata = requireHttpsMetadata;
            options.MapInboundClaims = false;
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"].FirstOrDefault();

                    if (!string.IsNullOrWhiteSpace(accessToken) &&
                        context.HttpContext.Request.Path.StartsWithSegments("/hubs/inventory"))
                    {
                        context.Token = accessToken;
                    }

                    return Task.CompletedTask;
                },

                OnAuthenticationFailed = ctx =>
                {
                    ctx.Response.Headers["x-auth-failed"] = ctx.Exception.GetType().Name;
                    ctx.Response.Headers["x-auth-message"] = ctx.Exception.Message;
                    return Task.CompletedTask;
                },

                OnTokenValidated = context =>
                {
                    if (context.SecurityToken is JwtSecurityToken jwt &&
                        jwt.Header.Alg is string alg &&
                        alg is not (SecurityAlgorithms.HmacSha256 or SecurityAlgorithms.HmacSha512))
                    {
                        context.Fail("Invalid token algorithm.");
                    }
                    return Task.CompletedTask;
                },

                OnChallenge = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
            };
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                RequireSignedTokens = true,

                ValidateIssuer = true,
                ValidIssuer = issuer,

                ValidateAudience = true,
                ValidAudience = audience,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),

                NameClaimType = "name",
                RoleClaimType = "role",

                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256, SecurityAlgorithms.HmacSha512 }
            };
        });
        return services;
    }
}

