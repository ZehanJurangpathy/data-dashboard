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

    public async Task<ApplicationUserDto> CreateAsync(ApplicationUserDto user, CancellationToken cancellationToken)
    {
        var entity = new ApplicationUser
        {
            Id = user.Id == Guid.Empty ? Guid.NewGuid() : user.Id,
            DisplayName = user.DisplayName.Trim(),
            Email = user.Email.Trim(),
            Role = user.Role,
            SqlEditorAuthorized = user.Role == UserRole.Analyst && user.SqlEditorAuthorized,
            IsActive = user.IsActive
        };

        dbContext.ApplicationUsers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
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
        entity.Email = user.Email.Trim();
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

    private static ApplicationUserDto ToDto(ApplicationUser user) =>
        new(user.Id, user.DisplayName, user.Email, user.Role, user.SqlEditorAuthorized, user.IsActive);
}
