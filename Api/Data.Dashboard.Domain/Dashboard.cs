namespace Data.Dashboard.Domain;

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

public sealed class Dashboard
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid OwnerUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public ICollection<DashboardComponent> Components { get; set; } = [];
    public ICollection<DashboardShare> Shares { get; set; } = [];
}

public sealed class DashboardComponent
{
    public Guid Id { get; set; }
    public Guid DashboardId { get; set; }
    public Guid SavedQueryId { get; set; }
    public DashboardComponentType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string ConfigurationJson { get; set; } = "{}";
}

public sealed class DashboardShare
{
    public Guid DashboardId { get; set; }
    public Guid UserId { get; set; }
    public bool CanEdit { get; set; }
}
