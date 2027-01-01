using System.Text.Json;

namespace Data.Dashboard.Application;

public enum DashboardComponentType
{
    Table,
    Bar,
    Line,
    Pie,
    Kpi,
    Area,
    Scatter
}

public sealed record DashboardComponentRequest(
    Guid? Id,
    Guid SavedQueryId,
    DashboardComponentType Type,
    string Title,
    int X,
    int Y,
    int Width,
    int Height,
    JsonElement? Configuration);

public sealed record DashboardComponentDto(
    Guid Id,
    Guid SavedQueryId,
    DashboardComponentType Type,
    string Title,
    int X,
    int Y,
    int Width,
    int Height,
    JsonElement Configuration);

public sealed record DashboardShareDto(
    Guid UserId,
    string DisplayName,
    string Email,
    bool CanEdit);

public sealed record DashboardDto(
    Guid Id,
    string Name,
    Guid OwnerUserId,
    IReadOnlyList<DashboardComponentDto> Components,
    IReadOnlyList<DashboardShareDto> Shares,
    bool CanEdit,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record SaveDashboardRequest(
    string Name,
    IReadOnlyList<DashboardComponentRequest> Components,
    IReadOnlyList<DashboardShareRequest> Shares);

public sealed record DashboardShareRequest(
    Guid UserId,
    bool CanEdit);

public sealed record DashboardComponentDataDto(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows,
    int RowCount,
    bool Truncated);

public interface IDashboardRepository
{
    Task<IReadOnlyList<DashboardDto>> GetAllAsync(
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<DashboardDto?> GetAsync(
        Guid id,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<DashboardDto> CreateAsync(
        string name,
        IReadOnlyList<DashboardComponentRequest> components,
        IReadOnlyList<DashboardShareRequest> shares,
        Guid ownerUserId,
        CancellationToken cancellationToken);
    Task<DashboardDto?> UpdateAsync(
        Guid id,
        string name,
        IReadOnlyList<DashboardComponentRequest> components,
        IReadOnlyList<DashboardShareRequest> shares,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(
        Guid id,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<DashboardDto?> SetShareAsync(
        Guid id,
        Guid userId,
        bool canEdit,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<DashboardDto?> RevokeShareAsync(
        Guid id,
        Guid userId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
    Task<DashboardComponentDataDto?> GetComponentDataAsync(
        Guid dashboardId,
        Guid componentId,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken cancellationToken);
}
