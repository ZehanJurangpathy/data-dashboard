using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.AspNetCore.Identity;
using MediatR;
using System.Net.Mail;

namespace Data.Dashboard.Commands;

public sealed record CreateUserCommand(
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    string TemporaryPassword,
    bool IsActive = true) : IRequest<ApplicationUserDto>;

public sealed class CreateUserCommandHandler(
    IApplicationUserRepository repository,
    IPasswordHasher<ApplicationUser> passwordHasher)
    : IRequestHandler<CreateUserCommand, ApplicationUserDto>
{
    public async Task<ApplicationUserDto> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            throw new ArgumentException("Display name is required.", nameof(request.DisplayName));
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required.", nameof(request.Email));
        }

        try
        {
            _ = new MailAddress(request.Email);
        }
        catch (FormatException)
        {
            throw new ArgumentException("A valid email address is required.", nameof(request.Email));
        }

        if (await repository.FindByEmailAsync(request.Email, cancellationToken) is not null)
        {
            throw new ArgumentException("A user with this email address already exists.", nameof(request.Email));
        }

        if (request.TemporaryPassword.Length is < 8 or > 16)
        {
            throw new ArgumentException("Password must contain between 8 and 16 characters.", nameof(request.TemporaryPassword));
        }

        if (request.SqlEditorAuthorized && request.Role != UserRole.Analyst)
        {
            throw new ArgumentException("SQL editor authorization can only be granted to analysts.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            DisplayName = request.DisplayName,
            Email = request.Email,
            Role = request.Role,
            SqlEditorAuthorized = request.Role == UserRole.Analyst && request.SqlEditorAuthorized,
            IsActive = request.IsActive,
            MustChangePassword = true
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.TemporaryPassword);

        return await repository.CreateAsync(user, cancellationToken);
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
    public async Task<ApplicationUserDto?> Handle(
        UpdateUserCommand request,
        CancellationToken cancellationToken)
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

        var existingEmail = await repository.FindByEmailAsync(request.Email, cancellationToken);
        if (existingEmail is not null && existingEmail.Id != request.Id)
        {
            throw new ArgumentException("A user with this email address already exists.", nameof(request.Email));
        }

        var wasActive = (await repository.FindByIdForAuthenticationAsync(request.Id, cancellationToken))?.IsActive
            ?? false;
        var updatedUser = await repository.UpdateAsync(
            new ApplicationUserDto(
                request.Id,
                request.DisplayName,
                request.Email,
                request.Role,
                request.SqlEditorAuthorized,
                request.IsActive),
            cancellationToken);
        if (wasActive && !request.IsActive)
        {
            await repository.RevokeRefreshTokensForUserAsync(
                request.Id,
                DateTimeOffset.UtcNow,
                cancellationToken);
            await repository.SaveAuthenticationChangesAsync(cancellationToken);
        }

        return updatedUser;
    }
}

public sealed record DeleteUserCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteUserCommandHandler(IApplicationUserRepository repository)
    : IRequestHandler<DeleteUserCommand, bool>
{
    public Task<bool> Handle(DeleteUserCommand request, CancellationToken cancellationToken) =>
        repository.DeleteAsync(request.Id, cancellationToken);
}
