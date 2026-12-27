using Data.Dashboard.Domain;

namespace Data.Dashboard.Api.Endpoints.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string? CurrentPassword, string NewPassword);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword,
    string ConfirmPassword);

public sealed record AuthenticatedUserResponse(
    Guid Id,
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool MustChangePassword);

public sealed record AuthenticationResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    AuthenticatedUserResponse User);
