using System.Collections;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text.Json;
using Dapper;
using Data.Dashboard.Application;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Data.Dashboard.Repositories;

public sealed class VisualQueryRepository(
    DataDashboardDbContext dbContext,
    IConnectionSecretProtector secretProtector,
    SqlServerConnectionTlsOptions tlsOptions,
    ILogger<VisualQueryRepository> logger) : IVisualQueryRepository
{
    private const int PreviewLimit = VisualQueryLimits.MaximumPreviewRows;
    private const int PreviewTimeoutSeconds = 30;

    public async Task<IReadOnlyList<VisualQuerySchemaTableDto>> GetSchemaAsync(
        Guid connectionId,
        CancellationToken cancellationToken)
    {
        var connectionTimer = Stopwatch.StartNew();
        await using var connection = await OpenConnectionAsync(connectionId, cancellationToken);
        connectionTimer.Stop();
        logger.LogInformation(
            "Opened SQL Server connection for schema lookup {ConnectionId} in {DurationMs} ms.",
            connectionId,
            connectionTimer.ElapsedMilliseconds);
        const string sql = """
            SELECT
                s.name AS [SchemaName],
                o.name AS [TableName],
                CASE o.type WHEN 'V' THEN 'View' ELSE 'Table' END AS [TableType],
                c.name AS [ColumnName],
                t.name AS [DataType],
                c.is_nullable AS [IsNullable]
            FROM sys.objects o
            INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
            INNER JOIN sys.columns c ON c.object_id = o.object_id
            INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE o.type IN ('U', 'V')
              AND s.name NOT IN ('sys', 'INFORMATION_SCHEMA')
            ORDER BY s.name, o.name, c.column_id;
            """;

        var queryTimer = Stopwatch.StartNew();
        var rows = await connection.QueryAsync<SchemaRow>(
            new CommandDefinition(
                sql,
                commandTimeout: PreviewTimeoutSeconds,
                cancellationToken: cancellationToken));
        queryTimer.Stop();
        logger.LogInformation(
            "Loaded SQL Server schema metadata for connection {ConnectionId} in {DurationMs} ms.",
            connectionId,
            queryTimer.ElapsedMilliseconds);
        return rows.GroupBy(row => new TableKey(row.SchemaName, row.TableName))
            .Select(group =>
            {
                var first = group.First();
                return new VisualQuerySchemaTableDto(
                    first.SchemaName,
                    first.TableName,
                    first.TableType,
                    group
                        .Select(row => new VisualQueryColumnMetadataDto(
                            row.ColumnName,
                            row.DataType,
                            row.IsNullable))
                        .ToList());
            })
            .ToList();
    }

    public async Task<VisualQueryPreviewDto> PreviewAsync(
        VisualQueryDefinition definition,
        CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(definition.Limit, 1, PreviewLimit);
        var effectiveDefinition = definition with { Limit = limit };
        await ValidateDefinitionAsync(effectiveDefinition, cancellationToken);
        var generated = VisualQuerySqlBuilder.Build(effectiveDefinition);
        await using var connection = await OpenConnectionAsync(
            effectiveDefinition.ConnectionId,
            cancellationToken);

        var rows = await connection.QueryAsync(
            new CommandDefinition(
                generated.Sql,
                generated.Parameters,
                commandTimeout: PreviewTimeoutSeconds,
                cancellationToken: cancellationToken));

        var dictionaries = rows
            .Select(row => (IReadOnlyDictionary<string, object?>)ToDictionary(row))
            .ToList();
        var columns = dictionaries.Count == 0
            ? generated.OutputColumns
            : dictionaries[0].Keys.ToList();
        return new VisualQueryPreviewDto(
            columns,
            dictionaries,
            dictionaries.Count,
            dictionaries.Count >= limit);
    }

    private async Task<SqlConnection> OpenConnectionAsync(
        Guid connectionId,
        CancellationToken cancellationToken)
    {
        var stored = await dbContext.SqlServerConnections
            .AsNoTracking()
            .SingleOrDefaultAsync(connection => connection.Id == connectionId, cancellationToken);
        if (stored is null)
        {
            throw new InvalidOperationException("The SQL Server connection was not found.");
        }
        if (!stored.IsActive)
        {
            throw new InvalidOperationException("The SQL Server connection is disabled.");
        }

        var builder = new SqlConnectionStringBuilder(
            secretProtector.Unprotect(stored.EncryptedConnectionString))
        {
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = PreviewTimeoutSeconds,
            TrustServerCertificate = tlsOptions.TrustServerCertificate
        };
        var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private async Task ValidateDefinitionAsync(
        VisualQueryDefinition definition,
        CancellationToken cancellationToken)
    {
        var schema = await GetSchemaAsync(definition.ConnectionId, cancellationToken);
        var tables = schema.ToDictionary(
            table => $"{table.Schema}.{table.Name}",
            table => table,
            StringComparer.OrdinalIgnoreCase);

        void ValidateTable(VisualQueryTableReference table)
        {
            if (!tables.TryGetValue($"{table.Schema}.{table.Name}", out var metadata))
            {
                throw new ArgumentException(
                    $"Unknown table or view '{table.Schema}.{table.Name}'.",
                    nameof(definition));
            }
            _ = metadata;
        }

        void ValidateColumn(VisualQueryTableReference table, string column)
        {
            ValidateTable(table);
            if (column == "*")
            {
                return;
            }
            var metadata = tables[$"{table.Schema}.{table.Name}"];
            if (!metadata.Columns.Any(item =>
                    string.Equals(item.Name, column, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException(
                    $"Unknown column '{table.Schema}.{table.Name}.{column}'.",
                    nameof(definition));
            }
        }

        ValidateTable(definition.BaseTable);
        foreach (var join in definition.Joins)
        {
            ValidateTable(join.Table);
            ValidateTable(join.LeftTable);
            ValidateColumn(join.LeftTable, join.LeftColumn);
            ValidateColumn(join.Table, join.RightColumn);
        }
        foreach (var column in definition.Columns)
        {
            ValidateColumn(column.Table, column.Name);
        }
        foreach (var filter in definition.Filters)
        {
            ValidateColumn(filter.Table, filter.Column);
        }
        foreach (var sort in definition.Sorts)
        {
            ValidateColumn(sort.Table, sort.Column);
        }
    }

    private static IReadOnlyDictionary<string, object?> ToDictionary(object row)
    {
        if (row is not IDictionary<string, object?> dictionary)
        {
            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in row.GetType().GetProperties())
            {
                values[property.Name] = property.GetValue(row);
            }
            return values;
        }
        return new Dictionary<string, object?>(dictionary, StringComparer.OrdinalIgnoreCase);
    }

    private sealed record SchemaRow(
        string SchemaName,
        string TableName,
        string TableType,
        string ColumnName,
        string DataType,
        bool IsNullable);

    private sealed record TableKey(string Schema, string Name);
}
