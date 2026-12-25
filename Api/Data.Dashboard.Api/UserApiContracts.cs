using Data.Dashboard.Domain;

public sealed record CreateUserRequest(
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool IsActive = true);

public sealed record UpdateUserRequest(
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool IsActive);
