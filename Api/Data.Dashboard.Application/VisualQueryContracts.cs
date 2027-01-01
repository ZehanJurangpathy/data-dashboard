namespace Data.Dashboard.Application;

public sealed record VisualQuerySchemaTableDto(
    string Schema,
    string Name,
    string Type,
    IReadOnlyList<VisualQueryColumnMetadataDto> Columns);

public sealed record VisualQueryColumnMetadataDto(
    string Name,
    string DataType,
    bool IsNullable);

public enum VisualQueryJoinType
{
    Inner,
    Left,
    Right
}

public enum VisualQueryFilterOperator
{
    Equal,
    NotEqual,
    In,
    Contains,
    StartsWith,
    IsNull,
    IsNotNull,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual
}

public enum VisualQueryAggregate
{
    Count,
    Sum,
    Average,
    Minimum,
    Maximum
}

public enum VisualQuerySortDirection
{
    Ascending,
    Descending
}

public sealed record VisualQueryTableReference(string Schema, string Name);

public sealed record VisualQueryJoin(
    VisualQueryJoinType Type,
    VisualQueryTableReference Table,
    VisualQueryTableReference LeftTable,
    string LeftColumn,
    string RightColumn);

public sealed record VisualQueryColumn(
    VisualQueryTableReference Table,
    string Name,
    string? Alias,
    VisualQueryAggregate? Aggregate);

public sealed record VisualQueryFilter(
    VisualQueryTableReference Table,
    string Column,
    VisualQueryFilterOperator Operator,
    IReadOnlyList<object?>? Values);

public sealed record VisualQuerySort(
    VisualQueryTableReference Table,
    string Column,
    VisualQuerySortDirection Direction);

public sealed record VisualQueryDefinition(
    Guid ConnectionId,
    VisualQueryTableReference BaseTable,
    IReadOnlyList<VisualQueryJoin> Joins,
    IReadOnlyList<VisualQueryColumn> Columns,
    IReadOnlyList<VisualQueryFilter> Filters,
    IReadOnlyList<VisualQuerySort> Sorts,
    int Limit);

public sealed record VisualQueryPreviewDto(
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows,
    int RowCount,
    bool Truncated);

public sealed record SavedQueryDto(
    Guid Id,
    string Name,
    Guid ConnectionId,
    VisualQueryDefinition Definition,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record SaveVisualQueryRequest(
    string Name,
    VisualQueryDefinition Definition);

public static class VisualQueryLimits
{
    public const int MaximumPreviewRows = 30;
}

public interface IVisualQueryRepository
{
    Task<IReadOnlyList<VisualQuerySchemaTableDto>> GetSchemaAsync(
        Guid connectionId,
        CancellationToken cancellationToken);
    Task<VisualQueryPreviewDto> PreviewAsync(
        VisualQueryDefinition definition,
        CancellationToken cancellationToken);
}

public interface ISavedQueryRepository
{
    Task<IReadOnlyList<SavedQueryDto>> GetAllAsync(
        Guid? connectionId,
        CancellationToken cancellationToken);
    Task<SavedQueryDto?> GetAsync(
        Guid id,
        CancellationToken cancellationToken);
    Task<SavedQueryDto> CreateAsync(
        string name,
        VisualQueryDefinition definition,
        Guid createdByUserId,
        CancellationToken cancellationToken);
    Task<SavedQueryDto?> UpdateAsync(
        Guid id,
        string name,
        VisualQueryDefinition definition,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
