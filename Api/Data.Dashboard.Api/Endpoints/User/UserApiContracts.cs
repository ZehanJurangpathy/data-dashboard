using Data.Dashboard.Domain;
using Data.Dashboard.Application;

namespace Data.Dashboard.Api.Endpoints.User;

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

public sealed record CreatedUserResponse(
    ApplicationUserDto User,
    string TemporaryPassword);
