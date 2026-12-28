using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using Data.Dashboard.Domain;
using Microsoft.IdentityModel.Tokens;

namespace Data.Dashboard.Api.Endpoints.Auth;

public static class PasswordRules
{
    public static bool IsValid(string? password) =>
        password is { Length: >= 8 and <= 16 };

    public static string GenerateTemporaryPassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%&*";
        return string.Create(16, alphabet, (characters, allowedCharacters) =>
        {
            for (var index = 0; index < characters.Length; index++)
            {
                characters[index] = allowedCharacters[System.Security.Cryptography.RandomNumberGenerator.GetInt32(allowedCharacters.Length)];
            }
        });
    }
}

public sealed class JwtTokenService(IConfiguration configuration)
{
    private readonly byte[] _signingKey =
        Convert.FromBase64String(configuration["Authentication:SigningKey"]
            ?? throw new InvalidOperationException("Authentication:SigningKey must be configured."));

    private readonly string _issuer = configuration["Authentication:Issuer"] ?? "DataDashboard";
    private readonly string _audience = configuration["Authentication:Audience"] ?? "DataDashboard";

    public static TimeSpan AccessTokenLifetime { get; } = TimeSpan.FromMinutes(15);

    public string CreateAccessToken(ApplicationUser user, DateTimeOffset issuedAtUtc)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("must_change_password", user.MustChangePassword ? "true" : "false"),
            new Claim("sql_editor_authorized", user.SqlEditorAuthorized ? "true" : "false")
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(_signingKey),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            _issuer,
            _audience,
            claims,
            issuedAtUtc.UtcDateTime,
            issuedAtUtc.Add(AccessTokenLifetime).UtcDateTime,
            credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public interface IPasswordResetEmailSender
{
    Task SendPasswordResetAsync(string email, string resetLink, CancellationToken cancellationToken);
}

public sealed class EmailDeliveryException(string message, Exception innerException)
    : Exception(message, innerException);

public sealed class SmtpPasswordResetEmailSender(IConfiguration configuration)
    : IPasswordResetEmailSender
{
    public async Task SendPasswordResetAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken)
    {
        var host = configuration["Smtp:Host"];
        var from = configuration["Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            throw new EmailDeliveryException(
                "Password reset email is not configured.",
                new InvalidOperationException("Set Smtp:Host and Smtp:From in protected runtime configuration."));
        }

        using var message = new MailMessage(from, email)
        {
            Subject = "Reset your Data Dashboard password",
            Body = $"Use this one-time link within one hour to reset your password:\n\n{resetLink}\n\nIf you did not request this, you can ignore this email."
        };
        using var client = new SmtpClient(host, int.TryParse(configuration["Smtp:Port"], out var port) ? port : 587)
        {
            EnableSsl = !bool.TryParse(configuration["Smtp:EnableSsl"], out var enableSsl) || enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        var username = configuration["Smtp:Username"];
        var password = configuration["Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException exception)
        {
            throw new EmailDeliveryException("Unable to deliver password reset email.", exception);
        }
    }
}
