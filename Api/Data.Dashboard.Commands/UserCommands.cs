using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using MediatR;

namespace Data.Dashboard.Commands;

public sealed record CreateUserCommand(
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool IsActive = true) : IRequest<ApplicationUserDto>;

public sealed class CreateUserCommandHandler(IApplicationUserRepository repository)
    : IRequestHandler<CreateUserCommand, ApplicationUserDto>
{
    public Task<ApplicationUserDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            throw new ArgumentException("Display name is required.", nameof(request.DisplayName));
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.", nameof(request.Email));
        }

        if (request.SqlEditorAuthorized && request.Role != UserRole.Analyst)
        {
            throw new ArgumentException("SQL editor authorization can only be granted to analysts.");
        }

        return repository.CreateAsync(
            new ApplicationUserDto(
                Guid.NewGuid(),
                request.DisplayName,
                request.Email,
                request.Role,
                request.SqlEditorAuthorized,
                request.IsActive),
            cancellationToken);
    }
}

public sealed record UpdateUserCommand(
    Guid Id,
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool IsActive) : IRequest<ApplicationUserDto?>;

public sealed class UpdateUserCommandHandler(IApplicationUserRepository repository)
    : IRequestHandler<UpdateUserCommand, ApplicationUserDto?>
{
    public Task<ApplicationUserDto?> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            throw new ArgumentException("Display name is required.", nameof(request.DisplayName));
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.", nameof(request.Email));
        }

        if (request.SqlEditorAuthorized && request.Role != UserRole.Analyst)
        {
            throw new ArgumentException("SQL editor authorization can only be granted to analysts.");
        }

        return repository.UpdateAsync(
            new ApplicationUserDto(
                request.Id,
                request.DisplayName,
                request.Email,
                request.Role,
                request.SqlEditorAuthorized,
                request.IsActive),
            cancellationToken);
    }
}

public sealed record DeleteUserCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteUserCommandHandler(IApplicationUserRepository repository)
    : IRequestHandler<DeleteUserCommand, bool>
{
    public Task<bool> Handle(DeleteUserCommand request, CancellationToken cancellationToken) =>
        repository.DeleteAsync(request.Id, cancellationToken);
}
