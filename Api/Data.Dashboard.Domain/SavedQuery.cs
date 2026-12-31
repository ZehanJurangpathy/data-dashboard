namespace Data.Dashboard.Domain;

public sealed class SavedQuery
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid ConnectionId { get; set; }
    public string DefinitionJson { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
