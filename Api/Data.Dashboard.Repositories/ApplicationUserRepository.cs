using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class ApplicationUserRepository(DataDashboardDbContext dbContext)
    : IApplicationUserRepository
{
    public async Task<IReadOnlyList<ApplicationUserDto>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = await dbContext.ApplicationUsers
            .AsNoTracking()
            .OrderBy(user => user.DisplayName)
            .ToListAsync(cancellationToken);

        return users.Select(ToDto).ToList();
    }

    public async Task<ApplicationUserDto?> GetUserAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await dbContext.ApplicationUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return user is null ? null : ToDto(user);
    }

    public async Task<ApplicationUserDto> CreateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        user.Email = user.Email.Trim().ToLowerInvariant();
        user.DisplayName = user.DisplayName.Trim();
        dbContext.ApplicationUsers.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(user);
    }

    public async Task<ApplicationUserDto?> UpdateAsync(ApplicationUserDto user, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ApplicationUsers
            .SingleOrDefaultAsync(item => item.Id == user.Id, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        entity.DisplayName = user.DisplayName.Trim();
        entity.Email = user.Email.Trim().ToLowerInvariant();
        entity.Role = user.Role;
        entity.SqlEditorAuthorized = user.Role == UserRole.Analyst && user.SqlEditorAuthorized;
        entity.IsActive = user.IsActive;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ApplicationUsers
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        dbContext.ApplicationUsers.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<ApplicationUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken) =>
        dbContext.ApplicationUsers.SingleOrDefaultAsync(
            user => user.Email.ToLower() == email.Trim().ToLower(),
            cancellationToken);

    public Task<ApplicationUser?> FindByIdForAuthenticationAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        dbContext.ApplicationUsers.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        dbContext.RefreshTokens.SingleOrDefaultAsync(
            token => token.TokenHash == tokenHash,
            cancellationToken);

    public async Task AddRefreshTokenAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken) =>
        await dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);

    public async Task RevokeRefreshTokensForUserAsync(
        Guid userId,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken)
    {
        var refreshTokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var refreshToken in refreshTokens)
        {
            refreshToken.RevokedAtUtc = revokedAtUtc;
        }
    }

    public Task SaveAuthenticationChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private static ApplicationUserDto ToDto(ApplicationUser user) =>
        new(user.Id, user.DisplayName, user.Email, user.Role, user.SqlEditorAuthorized, user.IsActive);
}
