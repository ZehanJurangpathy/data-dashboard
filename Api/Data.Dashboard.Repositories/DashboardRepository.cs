using System.Text.Json;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class DashboardRepository(
    DataDashboardDbContext dbContext,
    ISavedQueryRepository savedQueryRepository,
    IVisualQueryRepository visualQueryRepository,
    TimeProvider timeProvider) : IDashboardRepository
{
    public async Task<IReadOnlyList<DashboardDto>> GetAllAsync(
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Dashboards
            .AsNoTracking()
            .Include(dashboard => dashboard.Components)
            .Include(dashboard => dashboard.Shares)
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(dashboard =>
                dashboard.OwnerUserId == callerUserId
                || dashboard.Shares.Any(share => share.UserId == callerUserId));
        }

        var dashboards = await query
            .OrderByDescending(dashboard => dashboard.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
        return await ToDtosAsync(dashboards, callerUserId, isAdmin, cancellationToken);
    }

    public async Task<DashboardDto?> GetAsync(
        Guid id,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .AsNoTracking()
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dashboard is null || !await CanViewAsync(dashboard, callerUserId, isAdmin, cancellationToken))
        {
            return null;
        }

        var result = await ToDtosAsync([dashboard], callerUserId, isAdmin, cancellationToken);
        return result[0];
    }

    public async Task<DashboardDto> CreateAsync(
        string name,
        IReadOnlyList<DashboardComponentRequest> components,
        IReadOnlyList<DashboardShareRequest> shares,
        Guid ownerUserId,
        CancellationToken cancellationToken)
    {
        Validate(name, components, shares);
        await EnsureNameIsAvailableAsync(name, null, cancellationToken);
        await ValidateSavedQueriesAsync(components, cancellationToken);
        await ValidateShareUsersAsync(shares, cancellationToken);

        var now = timeProvider.GetUtcNow();
        var dashboard = new Domain.Dashboard
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            OwnerUserId = ownerUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        AddComponents(dashboard, components);
        dashboard.Shares = shares
            .Where(share => share.UserId != ownerUserId)
            .GroupBy(share => share.UserId)
            .Select(group => group.First())
            .Select(share => new DashboardShare
            {
                DashboardId = dashboard.Id,
                UserId = share.UserId,
                CanEdit = share.CanEdit
            })
            .ToList();

        dbContext.Dashboards.Add(dashboard);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await GetAsync(dashboard.Id, ownerUserId, true, cancellationToken))!;
    }

    public async Task<DashboardDto?> UpdateAsync(
        Guid id,
        string name,
        IReadOnlyList<DashboardComponentRequest> components,
        IReadOnlyList<DashboardShareRequest> shares,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dashboard is null || !await CanEditAsync(dashboard, callerUserId, isAdmin, cancellationToken))
        {
            return null;
        }

        Validate(name, components, shares);
        await EnsureNameIsAvailableAsync(name, id, cancellationToken);
        await ValidateSavedQueriesAsync(components, cancellationToken);
        await ValidateShareUsersAsync(shares, cancellationToken);

        dashboard.Name = name.Trim();
        dashboard.UpdatedAtUtc = timeProvider.GetUtcNow();

        var requestedComponentIds = components
            .Where(component => component.Id.HasValue)
            .Select(component => component.Id!.Value)
            .ToHashSet();
        var componentsToRemove = dashboard.Components
            .Where(component => !requestedComponentIds.Contains(component.Id))
            .ToList();
        dbContext.DashboardComponents.RemoveRange(componentsToRemove);

        foreach (var componentRequest in components)
        {
            var existing = componentRequest.Id.HasValue
                ? dashboard.Components.SingleOrDefault(
                    component => component.Id == componentRequest.Id.Value)
                : null;
            if (existing is null)
            {
                dashboard.Components.Add(new DashboardComponent
                {
                    Id = Guid.NewGuid(),
                    DashboardId = dashboard.Id,
                    SavedQueryId = componentRequest.SavedQueryId,
                    Type = (Data.Dashboard.Domain.DashboardComponentType)componentRequest.Type,
                    Title = componentRequest.Title.Trim(),
                    X = componentRequest.X,
                    Y = componentRequest.Y,
                    Width = componentRequest.Width,
                    Height = componentRequest.Height,
                    ConfigurationJson = componentRequest.Configuration.HasValue
                        ? componentRequest.Configuration.Value.GetRawText()
                        : "{}"
                });
            }
            else
            {
                existing.SavedQueryId = componentRequest.SavedQueryId;
                existing.Type = (Data.Dashboard.Domain.DashboardComponentType)componentRequest.Type;
                existing.Title = componentRequest.Title.Trim();
                existing.X = componentRequest.X;
                existing.Y = componentRequest.Y;
                existing.Width = componentRequest.Width;
                existing.Height = componentRequest.Height;
                existing.ConfigurationJson = componentRequest.Configuration.HasValue
                    ? componentRequest.Configuration.Value.GetRawText()
                    : "{}";
            }
        }

        var requestedShareIds = shares
            .Where(share => share.UserId != dashboard.OwnerUserId)
            .Select(share => share.UserId)
            .ToHashSet();
        var sharesToRemove = dashboard.Shares
            .Where(share => !requestedShareIds.Contains(share.UserId))
            .ToList();
        dbContext.DashboardShares.RemoveRange(sharesToRemove);

        foreach (var shareRequest in shares
                     .Where(share => share.UserId != dashboard.OwnerUserId)
                     .GroupBy(share => share.UserId)
                     .Select(group => group.First()))
        {
            var existing = dashboard.Shares.SingleOrDefault(
                share => share.UserId == shareRequest.UserId);
            if (existing is null)
            {
                dashboard.Shares.Add(new DashboardShare
                {
                    DashboardId = dashboard.Id,
                    UserId = shareRequest.UserId,
                    CanEdit = shareRequest.CanEdit
                });
            }
            else
            {
                existing.CanEdit = shareRequest.CanEdit;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, callerUserId, isAdmin, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dashboard is null
            || (!isAdmin && dashboard.OwnerUserId != callerUserId))
        {
            return false;
        }

        dbContext.Dashboards.Remove(dashboard);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<DashboardDto?> SetShareAsync(
        Guid id,
        Guid userId,
        bool canEdit,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dashboard is null
            || (!isAdmin && dashboard.OwnerUserId != callerUserId))
        {
            return null;
        }
        if (userId == dashboard.OwnerUserId)
        {
            throw new ArgumentException("The dashboard owner cannot be added as a named share.", nameof(userId));
        }
        if (!await dbContext.ApplicationUsers.AnyAsync(
                user => user.Id == userId && user.IsActive,
                cancellationToken))
        {
            throw new ArgumentException("The share user is missing or inactive.", nameof(userId));
        }

        var share = dashboard.Shares.SingleOrDefault(item => item.UserId == userId);
        if (share is null)
        {
            dashboard.Shares.Add(new DashboardShare
            {
                DashboardId = dashboard.Id,
                UserId = userId,
                CanEdit = canEdit
            });
        }
        else
        {
            share.CanEdit = canEdit;
        }
        dashboard.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, callerUserId, isAdmin, cancellationToken);
    }

    public async Task<DashboardDto?> RevokeShareAsync(
        Guid id,
        Guid userId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (dashboard is null
            || (!isAdmin && dashboard.OwnerUserId != callerUserId))
        {
            return null;
        }

        var share = dashboard.Shares.SingleOrDefault(item => item.UserId == userId);
        if (share is null)
        {
            return await GetAsync(id, callerUserId, isAdmin, cancellationToken);
        }

        dbContext.DashboardShares.Remove(share);
        dashboard.Shares.Remove(share);
        dashboard.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, callerUserId, isAdmin, cancellationToken);
    }

    public async Task<DashboardComponentDataDto?> GetComponentDataAsync(
        Guid dashboardId,
        Guid componentId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var dashboard = await dbContext.Dashboards
            .AsNoTracking()
            .Include(item => item.Components)
            .Include(item => item.Shares)
            .SingleOrDefaultAsync(item => item.Id == dashboardId, cancellationToken);
        if (dashboard is null || !await CanViewAsync(dashboard, callerUserId, isAdmin, cancellationToken))
        {
            return null;
        }

        var component = dashboard.Components.SingleOrDefault(item => item.Id == componentId);
        if (component is null)
        {
            return null;
        }

        var savedQuery = await savedQueryRepository.GetAsync(component.SavedQueryId, cancellationToken);
        if (savedQuery is null)
        {
            return null;
        }

        var definition = savedQuery.Definition with
        {
            Limit = Math.Clamp(savedQuery.Definition.Limit, 1, 30)
        };
        var preview = await visualQueryRepository.PreviewAsync(definition, cancellationToken);
        return new DashboardComponentDataDto(
            preview.Columns,
            preview.Rows,
            preview.RowCount,
            preview.Truncated);
    }

    private async Task<IReadOnlyList<DashboardDto>> ToDtosAsync(
        IReadOnlyList<Domain.Dashboard> dashboards,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var userIds = dashboards
            .SelectMany(dashboard => dashboard.Shares.Select(share => share.UserId))
            .Concat(dashboards.Select(dashboard => dashboard.OwnerUserId))
            .Distinct()
            .ToList();
        var users = await dbContext.ApplicationUsers
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, cancellationToken);

        return dashboards.Select(dashboard =>
        {
            var canEdit = isAdmin
                || dashboard.OwnerUserId == callerUserId
                || dashboard.Shares.Any(share => share.UserId == callerUserId && share.CanEdit);
            var shares = dashboard.Shares
                .Select(share =>
                {
                    users.TryGetValue(share.UserId, out var user);
                    return new DashboardShareDto(
                        share.UserId,
                        user?.DisplayName ?? "Unknown user",
                        user?.Email ?? string.Empty,
                        share.CanEdit);
                })
                .OrderBy(share => share.DisplayName)
                .ToList();
            var components = dashboard.Components
                .OrderBy(component => component.Y)
                .ThenBy(component => component.X)
                .Select(component => new DashboardComponentDto(
                    component.Id,
                    component.SavedQueryId,
                    (Data.Dashboard.Application.DashboardComponentType)component.Type,
                    component.Title,
                    component.X,
                    component.Y,
                    component.Width,
                    component.Height,
                    JsonSerializer.Deserialize<JsonElement>(
                        component.ConfigurationJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })))
                .ToList();
            return new DashboardDto(
                dashboard.Id,
                dashboard.Name,
                dashboard.OwnerUserId,
                components,
                shares,
                canEdit,
                dashboard.CreatedAtUtc,
                dashboard.UpdatedAtUtc);
        }).ToList();
    }

    private async Task<bool> CanViewAsync(
        Domain.Dashboard dashboard,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        return isAdmin
            || dashboard.OwnerUserId == callerUserId
            || dashboard.Shares.Any(share => share.UserId == callerUserId);
    }

    private async Task<bool> CanEditAsync(
        Domain.Dashboard dashboard,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        return isAdmin
            || dashboard.OwnerUserId == callerUserId
            || dashboard.Shares.Any(share => share.UserId == callerUserId && share.CanEdit);
    }

    private void AddComponents(
        Domain.Dashboard dashboard,
        IReadOnlyList<DashboardComponentRequest> components)
    {
        foreach (var component in components)
        {
            dashboard.Components.Add(new DashboardComponent
            {
                Id = Guid.NewGuid(),
                DashboardId = dashboard.Id,
                SavedQueryId = component.SavedQueryId,
                Type = (Data.Dashboard.Domain.DashboardComponentType)component.Type,
                Title = component.Title.Trim(),
                X = component.X,
                Y = component.Y,
                Width = component.Width,
                Height = component.Height,
                ConfigurationJson = component.Configuration.HasValue
                    ? component.Configuration.Value.GetRawText()
                    : "{}"
            });
        }
    }

    private static void Validate(
        string name,
        IReadOnlyList<DashboardComponentRequest> components,
        IReadOnlyList<DashboardShareRequest> shares)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("Dashboard name is required and must be 200 characters or fewer.", nameof(name));
        }
        if (components.Count > 100)
        {
            throw new ArgumentException("A dashboard cannot contain more than 100 components.", nameof(components));
        }
        foreach (var component in components)
        {
            if (component.SavedQueryId == Guid.Empty)
            {
                throw new ArgumentException("Every dashboard component requires a saved query.", nameof(components));
            }
            if (string.IsNullOrWhiteSpace(component.Title) || component.Title.Trim().Length > 200)
            {
                throw new ArgumentException("Component titles are required and must be 200 characters or fewer.", nameof(components));
            }
            if (component.X < 0 ||
                component.Y < 0 ||
                component.Width < 1 ||
                component.Width > 12 ||
                component.X + component.Width > 12 ||
                component.Height < 1 ||
                component.Height > 100)
            {
                throw new ArgumentException("Component layout values must be valid.", nameof(components));
            }
        }
        if (shares.Count > 500)
        {
            throw new ArgumentException("A dashboard cannot have more than 500 named shares.", nameof(shares));
        }
    }

    private async Task EnsureNameIsAvailableAsync(
        string name,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToUpperInvariant();
        var matches = dbContext.Dashboards.Where(dashboard => dashboard.Name.ToUpper() == normalized);
        if (excludedId.HasValue)
        {
            matches = matches.Where(dashboard => dashboard.Id != excludedId.Value);
        }
        if (await matches.AnyAsync(cancellationToken))
        {
            throw new ArgumentException("A dashboard with this name already exists.", nameof(name));
        }
    }

    private async Task ValidateSavedQueriesAsync(
        IReadOnlyList<DashboardComponentRequest> components,
        CancellationToken cancellationToken)
    {
        foreach (var component in components)
        {
            if (await savedQueryRepository.GetAsync(component.SavedQueryId, cancellationToken) is null)
            {
                throw new ArgumentException("A dashboard component references a missing saved query.", nameof(components));
            }
        }
    }

    private async Task ValidateShareUsersAsync(
        IReadOnlyList<DashboardShareRequest> shares,
        CancellationToken cancellationToken)
    {
        foreach (var share in shares)
        {
            if (!await dbContext.ApplicationUsers.AnyAsync(
                    user => user.Id == share.UserId && user.IsActive,
                    cancellationToken))
            {
                throw new ArgumentException("A dashboard share references a missing or inactive user.", nameof(shares));
            }
        }
    }
}
