using Data.Dashboard.Domain;

namespace Data.Dashboard.Application;

public sealed record ApplicationUserDto(
    Guid Id,
    string DisplayName,
    string Email,
    UserRole Role,
    bool SqlEditorAuthorized,
    bool IsActive);

public interface IApplicationUserRepository
{
    Task<IReadOnlyList<ApplicationUserDto>> GetUsersAsync(CancellationToken cancellationToken);
    Task<ApplicationUserDto?> GetUserAsync(Guid id, CancellationToken cancellationToken);
    Task<ApplicationUserDto> CreateAsync(ApplicationUser user, CancellationToken cancellationToken);
    Task<ApplicationUserDto?> UpdateAsync(ApplicationUserDto user, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<ApplicationUser?> FindByIdForAuthenticationAsync(Guid id, CancellationToken cancellationToken);
    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task RevokeRefreshTokensForUserAsync(Guid userId, DateTimeOffset revokedAtUtc, CancellationToken cancellationToken);
    Task SaveAuthenticationChangesAsync(CancellationToken cancellationToken);
}
