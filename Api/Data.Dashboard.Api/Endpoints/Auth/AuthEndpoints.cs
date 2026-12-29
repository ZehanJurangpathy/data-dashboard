using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Data.Dashboard.Api;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Data.Dashboard.Api.Endpoints.Auth;

public static class AuthEndpoints
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan PasswordResetTokenLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan AccountLockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly ApplicationUser DummyUser = new()
    {
        DisplayName = "Unavailable account",
        Email = "unavailable@example.invalid",
        IsActive = false
    };
    private static readonly string DummyPasswordHash =
        new PasswordHasher<ApplicationUser>().HashPassword(
            DummyUser,
            WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32)));
    private const int MaxFailedLoginAttempts = 5;
    private const string RefreshCookieName = "dashboard_refresh";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Authentication");

        auth.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("login");
        auth.MapPost("/refresh", RefreshAsync).AllowAnonymous();
        auth.MapPost("/logout", LogoutAsync).AllowAnonymous();
        auth.MapPost("/change-password", ChangePasswordAsync)
            .RequireAuthorization("AuthenticatedIdentity")
            .RequireRateLimiting("password-recovery");
        auth.MapPost("/forgot-password", ForgotPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting("password-recovery");
        auth.MapPost("/reset-password", ResetPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting("password-recovery");

        return app;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IApplicationUserRepository users,
        IAuditEventRepository auditEvents,
        IPasswordHasher<ApplicationUser> passwordHasher,
        JwtTokenService tokenService,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (string.IsNullOrWhiteSpace(request.Email) || request.Password is null)
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.login", "Failed", "User", null, null, cancellationToken);
            return Results.Unauthorized();
        }

        var user = await users.FindByEmailAsync(request.Email, cancellationToken);
        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.PasswordHash))
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, request.Password);
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                "auth.login",
                "Failed",
                "User",
                user?.Id.ToString(),
                null,
                cancellationToken);
            return Results.Unauthorized();
        }

        if (user.LockoutEndsAtUtc is { } lockoutEnd)
        {
            if (lockoutEnd > now)
            {
                passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "auth.login", "Failed", "User", user.Id.ToString(), null,
                    cancellationToken);
                return Results.Unauthorized();
            }

            user.LockoutEndsAtUtc = null;
            user.FailedLoginAttempts = 0;
        }

        var passwordVerification = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);
        if (passwordVerification == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
            {
                user.LockoutEndsAtUtc = now.Add(AccountLockoutDuration);
                user.FailedLoginAttempts = 0;
            }

            await users.SaveAuthenticationChangesAsync(cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.login", "Failed", "User", user.Id.ToString(), null,
                cancellationToken);
            return Results.Unauthorized();
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndsAtUtc = null;
        if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        await users.SaveAuthenticationChangesAsync(cancellationToken);
        var response = await IssueSessionAsync(user, users, tokenService, timeProvider, context, cancellationToken);
        await AuditEventRecorder.RecordAsync(
            auditEvents, context, "auth.login", "Succeeded", "User", user.Id.ToString(), null,
            cancellationToken);
        return response;
    }

    private static async Task<IResult> RefreshAsync(
        IApplicationUserRepository users,
        JwtTokenService tokenService,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!context.Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken)
            || string.IsNullOrWhiteSpace(rawToken))
        {
            return Results.Unauthorized();
        }

        var now = timeProvider.GetUtcNow();
        var oldToken = await users.FindRefreshTokenAsync(HashToken(rawToken), cancellationToken);
        var user = oldToken is null
            ? null
            : await users.FindByIdForAuthenticationAsync(oldToken.UserId, cancellationToken);
        if (oldToken is null
            || oldToken.RevokedAtUtc is not null
            || oldToken.ExpiresAtUtc <= now
            || user is null
            || !user.IsActive)
        {
            context.Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
            return Results.Unauthorized();
        }

        var nextRawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var nextTokenHash = HashToken(nextRawToken);
        oldToken.RevokedAtUtc = now;
        oldToken.ReplacedByTokenHash = nextTokenHash;
        await users.AddRefreshTokenAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = nextTokenHash,
                CreatedAtUtc = now,
                ExpiresAtUtc = now.Add(RefreshTokenLifetime)
            },
            cancellationToken);
        await users.SaveAuthenticationChangesAsync(cancellationToken);
        context.Response.Cookies.Append(
            RefreshCookieName,
            nextRawToken,
            RefreshCookieOptions(now.Add(RefreshTokenLifetime)));

        return Results.Ok(CreateAuthenticationResponse(user, tokenService, now));
    }

    private static async Task<IResult> LogoutAsync(
        IApplicationUserRepository users,
        IAuditEventRepository auditEvents,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        Guid? actorUserId = null;
        string? actorEmail = null;
        if (context.Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken)
            && !string.IsNullOrWhiteSpace(rawToken))
        {
            var storedToken = await users.FindRefreshTokenAsync(HashToken(rawToken), cancellationToken);
            if (storedToken is not null && storedToken.RevokedAtUtc is null)
            {
                actorUserId = storedToken.UserId;
                actorEmail = (await users.FindByIdForAuthenticationAsync(
                    storedToken.UserId,
                    cancellationToken))?.Email;
                storedToken.RevokedAtUtc = timeProvider.GetUtcNow();
                await users.SaveAuthenticationChangesAsync(cancellationToken);
            }
        }

        context.Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        await AuditEventRecorder.RecordAsync(
            auditEvents,
            context,
            "auth.logout",
            "Succeeded",
            "User",
            actorUserId?.ToString(),
            null,
            cancellationToken,
            actorUserId,
            actorEmail);
        return Results.NoContent();
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        IApplicationUserRepository users,
        IAuditEventRepository auditEvents,
        IPasswordHasher<ApplicationUser> passwordHasher,
        JwtTokenService tokenService,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!PasswordRules.IsValid(request.NewPassword))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-change", "Failed", "User", null, null,
                cancellationToken);
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["newPassword"] = ["Password must contain between 8 and 16 characters."]
            });
        }

        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-change", "Failed", "User", null, null,
                cancellationToken);
            return Results.Unauthorized();
        }

        var user = await users.FindByIdForAuthenticationAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-change", "Failed", "User", userId.ToString(), null,
                cancellationToken);
            return Results.Unauthorized();
        }

        if (!user.MustChangePassword
            && (string.IsNullOrEmpty(request.CurrentPassword)
                || passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    request.CurrentPassword) == PasswordVerificationResult.Failed))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-change", "Failed", "User", userId.ToString(), null,
                cancellationToken);
            return Results.Unauthorized();
        }

        var now = timeProvider.GetUtcNow();
        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        user.FailedLoginAttempts = 0;
        user.LockoutEndsAtUtc = null;
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAtUtc = null;
        await users.RevokeRefreshTokensForUserAsync(user.Id, now, cancellationToken);

        var rawRefreshToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        await users.AddRefreshTokenAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = HashToken(rawRefreshToken),
                CreatedAtUtc = now,
                ExpiresAtUtc = now.Add(RefreshTokenLifetime)
            },
            cancellationToken);
        await users.SaveAuthenticationChangesAsync(cancellationToken);
        context.Response.Cookies.Append(
            RefreshCookieName,
            rawRefreshToken,
            RefreshCookieOptions(now.Add(RefreshTokenLifetime)));

        await AuditEventRecorder.RecordAsync(
            auditEvents, context, "auth.password-change", "Succeeded", "User", user.Id.ToString(), null,
            cancellationToken);
        return Results.Ok(CreateAuthenticationResponse(user, tokenService, now));
    }

    private static async Task<IResult> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        IApplicationUserRepository users,
        IAuditEventRepository auditEvents,
        IPasswordResetEmailSender emailSender,
        IConfiguration configuration,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-reset.requested", "Accepted", "User", null, null,
                cancellationToken);
            return Results.Accepted();
        }

        var user = await users.FindByEmailAsync(request.Email, cancellationToken);
        var deliveryFailed = false;
        if (user is not null && user.IsActive)
        {
            var now = timeProvider.GetUtcNow();
            var rawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            user.PasswordResetTokenHash = HashToken(rawToken);
            user.PasswordResetExpiresAtUtc = now.Add(PasswordResetTokenLifetime);
            await users.SaveAuthenticationChangesAsync(cancellationToken);

            var resetUrl = configuration["Authentication:PasswordResetUrl"]
                ?? "http://localhost:5173/reset-password";
            var resetLink = QueryHelpers.AddQueryString(
                resetUrl,
                new Dictionary<string, string?>
                {
                    ["email"] = user.Email,
                    ["token"] = rawToken
                });

            try
            {
                await emailSender.SendPasswordResetAsync(user.Email, resetLink, cancellationToken);
            }
            catch (EmailDeliveryException exception)
            {
                deliveryFailed = true;
                loggerFactory.CreateLogger("PasswordRecovery")
                    .LogError(exception, "Password reset email delivery failed.");
            }
        }

        await AuditEventRecorder.RecordAsync(
            auditEvents,
            context,
            "auth.password-reset.requested",
            deliveryFailed ? "Failed" : "Accepted",
            "User",
            user?.Id.ToString(),
            null,
            cancellationToken);
        return Results.Accepted();
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        IApplicationUserRepository users,
        IAuditEventRepository auditEvents,
        IPasswordHasher<ApplicationUser> passwordHasher,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var invalidLink = Results.BadRequest(new
        {
            message = "This password reset link is no longer valid. Request a new link to reset your password."
        });

        if (request.Email is null
            || request.Token is null
            || !PasswordRules.IsValid(request.NewPassword)
            || !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "auth.password-reset.completed", "Failed", "User", null, null,
                cancellationToken);
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["newPassword"] = ["Passwords must match and contain between 8 and 16 characters."]
            });
        }

        var user = await users.FindByEmailAsync(request.Email, cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (user is null
            || !user.IsActive
            || user.PasswordResetTokenHash is null
            || user.PasswordResetExpiresAtUtc is not { } expiresAtUtc
            || expiresAtUtc <= now
            || !FixedTokenHashEquals(user.PasswordResetTokenHash, request.Token))
        {
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                "auth.password-reset.completed",
                "Failed",
                "User",
                user?.Id.ToString(),
                null,
                cancellationToken);
            return invalidLink;
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        user.FailedLoginAttempts = 0;
        user.LockoutEndsAtUtc = null;
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAtUtc = null;
        await users.RevokeRefreshTokensForUserAsync(user.Id, now, cancellationToken);
        await users.SaveAuthenticationChangesAsync(cancellationToken);
        await AuditEventRecorder.RecordAsync(
            auditEvents,
            context,
            "auth.password-reset.completed",
            "Succeeded",
            "User",
            user.Id.ToString(),
            null,
            cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> IssueSessionAsync(
        ApplicationUser user,
        IApplicationUserRepository users,
        JwtTokenService tokenService,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var rawRefreshToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        await users.AddRefreshTokenAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = HashToken(rawRefreshToken),
                CreatedAtUtc = now,
                ExpiresAtUtc = now.Add(RefreshTokenLifetime)
            },
            cancellationToken);
        await users.SaveAuthenticationChangesAsync(cancellationToken);
        context.Response.Cookies.Append(
            RefreshCookieName,
            rawRefreshToken,
            RefreshCookieOptions(now.Add(RefreshTokenLifetime)));

        return Results.Ok(CreateAuthenticationResponse(user, tokenService, now));
    }

    private static AuthenticationResponse CreateAuthenticationResponse(
        ApplicationUser user,
        JwtTokenService tokenService,
        DateTimeOffset now) =>
        new(
            tokenService.CreateAccessToken(user, now),
            now.Add(JwtTokenService.AccessTokenLifetime),
            new AuthenticatedUserResponse(
                user.Id,
                user.DisplayName,
                user.Email,
                user.Role,
                user.SqlEditorAuthorized,
                user.MustChangePassword));

    private static CookieOptions RefreshCookieOptions(DateTimeOffset? expiresAtUtc = null) =>
        new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = expiresAtUtc?.UtcDateTime
        };

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool FixedTokenHashEquals(string expectedHash, string rawToken)
    {
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(expectedHash),
                SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
