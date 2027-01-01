using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using Data.Dashboard.Repositories;
using Data.Dashboard.Api.Endpoints.Auth;
using Data.Dashboard.Api.Endpoints.Audit;
using Data.Dashboard.Api.Endpoints.Connections;
using Data.Dashboard.Api.Endpoints.User;
using Data.Dashboard.Api.Endpoints.VisualQuery;
using Data.Dashboard.Api.Endpoints.Dashboard;
using Data.Dashboard.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using MediatR;
using Scalar.AspNetCore;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var signingKey = builder.Configuration["Authentication:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) && builder.Environment.IsDevelopment())
{
    signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    builder.Configuration["Authentication:SigningKey"] = signingKey;
}

if (string.IsNullOrWhiteSpace(signingKey)
    || Convert.FromBase64String(signingKey).Length < 32)
{
    throw new InvalidOperationException(
        "Authentication:SigningKey must be a base64-encoded key of at least 32 bytes.");
}

var connectionEncryptionKey = builder.Configuration["Connections:EncryptionKey"];
if (string.IsNullOrWhiteSpace(connectionEncryptionKey))
{
    throw new InvalidOperationException(
        "Connections:EncryptionKey must be configured as a base64-encoded key of exactly 32 bytes.");
}

try
{
    if (Convert.FromBase64String(connectionEncryptionKey).Length != 32)
    {
        throw new InvalidOperationException(
            "Connections:EncryptionKey must be a base64-encoded key of exactly 32 bytes.");
    }
}
catch (FormatException exception)
{
    throw new InvalidOperationException(
        "Connections:EncryptionKey must be a base64-encoded key of exactly 32 bytes.",
        exception);
}

var issuer = builder.Configuration["Authentication:Issuer"] ?? "DataDashboard";
var audience = builder.Configuration["Authentication:Audience"] ?? "DataDashboard";
if (!builder.Environment.IsDevelopment())
{
    var resetUrl = builder.Configuration["Authentication:PasswordResetUrl"];
    if (!Uri.TryCreate(resetUrl, UriKind.Absolute, out var resetUri)
        || resetUri.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException(
            "Authentication:PasswordResetUrl must be an absolute HTTPS URL outside Development.");
    }

    if (string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"])
        || string.IsNullOrWhiteSpace(builder.Configuration["Smtp:From"]))
    {
        throw new InvalidOperationException(
            "Smtp:Host and Smtp:From must be configured outside Development.");
    }
}
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddMediatR(options =>
    options.RegisterServicesFromAssemblies(
        typeof(CommandsAssemblyMarker).Assembly,
        typeof(QueriesAssemblyMarker).Assembly));
builder.Services.AddDashboardRepositories(
    builder.Configuration,
    builder.Environment.IsDevelopment());
builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, PasswordHasher<ApplicationUser>>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IPasswordResetEmailSender, SmtpPasswordResetEmailSender>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                Convert.FromBase64String(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim("must_change_password", "false")
        .Build();
    options.AddPolicy(
        "AuthenticatedIdentity",
        policy => policy.RequireAuthenticatedUser().RequireClaim(ClaimTypes.NameIdentifier));
    options.AddPolicy(
        "AdminAccess",
        policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim("must_change_password", "false")
            .RequireRole(nameof(UserRole.Admin)));
    options.AddPolicy(
        "ConnectionUseAccess",
        policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim("must_change_password", "false")
            .RequireRole(nameof(UserRole.Admin), nameof(UserRole.Analyst)));
    options.AddPolicy(
        "SqlEditorAccess",
        policy => policy.RequireAssertion(context =>
            context.User.HasClaim("must_change_password", "false")
            && (context.User.IsInRole(nameof(UserRole.Admin))
                || (context.User.IsInRole(nameof(UserRole.Analyst))
                    && context.User.HasClaim("sql_editor_authorized", "true")))));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("password-recovery", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
    await dbContext.EnsureAuthenticationSchemaAsync();
    await dbContext.EnsureConnectionAuditSchemaAsync();
    await dbContext.EnsureVisualQuerySchemaAsync();
    await dbContext.EnsureDashboardSchemaAsync();

    var users = scope.ServiceProvider.GetRequiredService<Data.Dashboard.Application.IApplicationUserRepository>();
    var bootstrapEmail = app.Configuration["BootstrapAdmin:Email"];
    var bootstrapPassword = app.Configuration["BootstrapAdmin:Password"];
    var bootstrapDisplayName = app.Configuration["BootstrapAdmin:DisplayName"] ?? "Administrator";
    if (!string.IsNullOrWhiteSpace(bootstrapEmail)
        || !string.IsNullOrWhiteSpace(bootstrapPassword))
    {
        if (string.IsNullOrWhiteSpace(bootstrapEmail)
            || !PasswordRules.IsValid(bootstrapPassword))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Email and an 8-16 character BootstrapAdmin:Password must both be configured.");
        }

        var existingAdmin = await users.FindByEmailAsync(bootstrapEmail, CancellationToken.None);
        if (existingAdmin is null)
        {
            var admin = new ApplicationUser
            {
                DisplayName = bootstrapDisplayName,
                Email = bootstrapEmail,
                Role = UserRole.Admin,
                IsActive = true,
                MustChangePassword = true
            };
            admin.PasswordHash = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<ApplicationUser>>()
                .HashPassword(admin, bootstrapPassword!);
            await users.CreateAsync(admin, CancellationToken.None);
        }
        else if (string.IsNullOrEmpty(existingAdmin.PasswordHash))
        {
            existingAdmin.Role = UserRole.Admin;
            existingAdmin.IsActive = true;
            existingAdmin.MustChangePassword = true;
            existingAdmin.PasswordHash = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<ApplicationUser>>()
                .HashPassword(existingAdmin, bootstrapPassword!);
            await users.SaveAuthenticationChangesAsync(CancellationToken.None);
        }
    }

    if (!builder.Environment.IsDevelopment()
        && !(await users.GetUsersAsync(CancellationToken.None))
            .Any(user => user.Role == UserRole.Admin && user.IsActive))
    {
        throw new InvalidOperationException(
            "Configure BootstrapAdmin:Email and BootstrapAdmin:Password to create the initial active Admin.");
    }
}

app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" })).AllowAnonymous();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapSqlServerConnectionEndpoints();
app.MapAuditEventEndpoints();
app.MapVisualQueryEndpoints();
app.MapDashboardEndpoints();

app.Run();

public partial class Program
{
}
