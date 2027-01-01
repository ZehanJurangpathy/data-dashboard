using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using Data.Dashboard.Application;

namespace Data.Dashboard.Repositories;

public sealed record GeneratedVisualQuery(
    string Sql,
    DynamicParameters Parameters,
    IReadOnlyList<string> OutputColumns);

public static partial class VisualQuerySqlBuilder
{
    public static GeneratedVisualQuery Build(VisualQueryDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.ConnectionId == Guid.Empty)
        {
            throw new ArgumentException("A SQL Server connection is required.", nameof(definition));
        }
        if (definition.Columns.Count == 0)
        {
            throw new ArgumentException("At least one output column is required.", nameof(definition));
        }

        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var alias = "t0";
        var baseKey = TableKey(definition.BaseTable);
        aliases[baseKey] = alias;
        for (var joinIndex = 0; joinIndex < definition.Joins.Count; joinIndex++)
        {
            var joinedTable = definition.Joins[joinIndex].Table;
            aliases[TableKey(joinedTable)] = $"t{joinIndex + 1}";
        }

        var sql = new StringBuilder();
        sql.Append("SELECT TOP (@__limit) ");

        var parameters = new DynamicParameters();
        parameters.Add(
            "@__limit",
            Math.Clamp(definition.Limit, 1, VisualQueryLimits.MaximumPreviewRows));
        var outputColumns = new List<string>();
        var groupBy = new List<string>();
        var parameterIndex = 0;

        for (var index = 0; index < definition.Columns.Count; index++)
        {
            if (index > 0)
            {
                sql.Append(", ");
            }

            var column = definition.Columns[index];
            var tableAlias = ResolveAlias(aliases, column.Table);
            var identifier = QuoteIdentifier(column.Name);
            var expression = column.Aggregate switch
            {
                null => $"[{tableAlias}].{identifier}",
                VisualQueryAggregate.Count when column.Name == "*" => "COUNT(*)",
                VisualQueryAggregate.Count => $"COUNT([{tableAlias}].{identifier})",
                VisualQueryAggregate.Sum => $"SUM([{tableAlias}].{identifier})",
                VisualQueryAggregate.Average => $"AVG([{tableAlias}].{identifier})",
                VisualQueryAggregate.Minimum => $"MIN([{tableAlias}].{identifier})",
                VisualQueryAggregate.Maximum => $"MAX([{tableAlias}].{identifier})",
                _ => throw new ArgumentException("The aggregation is invalid.", nameof(definition))
            };

            var outputName = string.IsNullOrWhiteSpace(column.Alias)
                ? (column.Aggregate is null ? column.Name : $"{column.Aggregate}_{column.Name}")
                : column.Alias.Trim();
            ValidateIdentifier(outputName, "output column alias");
            sql.Append(expression).Append(" AS ").Append(QuoteIdentifier(outputName));
            outputColumns.Add(outputName);
            if (column.Aggregate is null)
            {
                groupBy.Add(expression);
            }
        }

        sql.Append(" FROM ")
            .Append(QuoteTable(definition.BaseTable))
            .Append(" AS [t0]");

        for (var joinIndex = 0; joinIndex < definition.Joins.Count; joinIndex++)
        {
            var join = definition.Joins[joinIndex];
            var joinedAlias = $"t{joinIndex + 1}";
            var leftAlias = ResolveAlias(aliases, join.LeftTable);

            var joinKeyword = join.Type switch
            {
                VisualQueryJoinType.Inner => "INNER JOIN",
                VisualQueryJoinType.Left => "LEFT JOIN",
                VisualQueryJoinType.Right => "RIGHT JOIN",
                _ => throw new ArgumentException("The join type is invalid.", nameof(definition))
            };
            sql.Append(' ').Append(joinKeyword).Append(' ')
                .Append(QuoteTable(join.Table)).Append(" AS [").Append(joinedAlias).Append("] ON ")
                .Append('[').Append(leftAlias).Append("].").Append(QuoteIdentifier(join.LeftColumn))
                .Append(" = [").Append(joinedAlias).Append("].").Append(QuoteIdentifier(join.RightColumn));
        }

        if (definition.Filters.Count > 0)
        {
            sql.Append(" WHERE ");
            for (var filterIndex = 0; filterIndex < definition.Filters.Count; filterIndex++)
            {
                if (filterIndex > 0)
                {
                    sql.Append(" AND ");
                }

                var filter = definition.Filters[filterIndex];
                var tableAlias = ResolveAlias(aliases, filter.Table);
                var column = $"[{tableAlias}].{QuoteIdentifier(filter.Column)}";

                switch (filter.Operator)
                {
                    case VisualQueryFilterOperator.IsNull:
                        sql.Append(column).Append(" IS NULL");
                        break;
                    case VisualQueryFilterOperator.IsNotNull:
                        sql.Append(column).Append(" IS NOT NULL");
                        break;
                    case VisualQueryFilterOperator.In:
                        var values = filter.Values ?? [];
                        if (values.Count == 0)
                        {
                            throw new ArgumentException("IN filters require at least one value.", nameof(definition));
                        }
                        sql.Append(column).Append(" IN (");
                        for (var valueIndex = 0; valueIndex < values.Count; valueIndex++)
                        {
                            if (valueIndex > 0)
                            {
                                sql.Append(", ");
                            }
                            var parameterName = $"@p{parameterIndex++}";
                            sql.Append(parameterName);
                            parameters.Add(parameterName, NormalizeValue(values[valueIndex]));
                        }
                        sql.Append(')');
                        break;
                    case VisualQueryFilterOperator.Contains:
                        AppendParameterizedFilter(sql, parameters, column, "LIKE", filter, "Contains", ref parameterIndex, "%");
                        break;
                    case VisualQueryFilterOperator.StartsWith:
                        AppendParameterizedFilter(sql, parameters, column, "LIKE", filter, "StartsWith", ref parameterIndex, "");
                        break;
                    default:
                        var comparison = filter.Operator switch
                        {
                            VisualQueryFilterOperator.Equal => "=",
                            VisualQueryFilterOperator.NotEqual => "<>",
                            VisualQueryFilterOperator.GreaterThan => ">",
                            VisualQueryFilterOperator.GreaterThanOrEqual => ">=",
                            VisualQueryFilterOperator.LessThan => "<",
                            VisualQueryFilterOperator.LessThanOrEqual => "<=",
                            _ => throw new ArgumentException("The filter operator is invalid.", nameof(definition))
                        };
                        var oneParameter = $"@p{parameterIndex++}";
                        sql.Append(column).Append(' ').Append(comparison).Append(' ').Append(oneParameter);
                        parameters.Add(oneParameter, NormalizeValue(GetSingleFilterValue(filter)));
                        break;
                }
            }
        }

        if (groupBy.Count > 0 && definition.Columns.Any(column => column.Aggregate is not null))
        {
            sql.Append(" GROUP BY ").Append(string.Join(", ", groupBy));
        }

        if (definition.Sorts.Count > 0)
        {
            sql.Append(" ORDER BY ");
            for (var sortIndex = 0; sortIndex < definition.Sorts.Count; sortIndex++)
            {
                if (sortIndex > 0)
                {
                    sql.Append(", ");
                }
                var sort = definition.Sorts[sortIndex];
                var tableAlias = ResolveAlias(aliases, sort.Table);
                sql.Append('[').Append(tableAlias).Append("].").Append(QuoteIdentifier(sort.Column));
                sql.Append(sort.Direction == VisualQuerySortDirection.Descending ? " DESC" : " ASC");
            }
        }

        sql.Append(';');
        return new GeneratedVisualQuery(sql.ToString(), parameters, outputColumns);
    }

    private static void AppendParameterizedFilter(
        StringBuilder sql,
        DynamicParameters parameters,
        string column,
        string comparison,
        VisualQueryFilter filter,
        string operatorName,
        ref int parameterIndex,
        string prefix)
    {
        var value = NormalizeValue(GetSingleFilterValue(filter))?.ToString() ?? string.Empty;
        var parameterName = $"@p{parameterIndex++}";
        var parameterValue = operatorName == "Contains"
            ? $"%{value}%"
            : $"{value}%";
        sql.Append(column).Append(' ').Append(comparison).Append(' ').Append(parameterName);
        parameters.Add(parameterName, parameterValue);
    }

    private static object? GetSingleFilterValue(VisualQueryFilter filter)
    {
        var values = filter.Values ?? [];
        if (values.Count != 1)
        {
            throw new ArgumentException("This filter requires exactly one value.", nameof(filter));
        }
        return values[0];
    }

    private static object? NormalizeValue(object? value)
    {
        if (value is JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number when element.TryGetInt64(out var integer) => integer,
                JsonValueKind.Number => element.GetDecimal(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => element.GetRawText()
            };
        }
        return value;
    }

    private static string ResolveAlias(
        IReadOnlyDictionary<string, string> aliases,
        VisualQueryTableReference table)
    {
        var key = TableKey(table);
        if (!aliases.TryGetValue(key, out var alias))
        {
            throw new ArgumentException(
                $"The table {table.Schema}.{table.Name} is not in the query.",
                nameof(table));
        }
        return alias;
    }

    private static string QuoteTable(VisualQueryTableReference table)
    {
        return $"{QuoteIdentifier(table.Schema)}.{QuoteIdentifier(table.Name)}";
    }

    private static string QuoteIdentifier(string identifier)
    {
        ValidateIdentifier(identifier, "SQL identifier");
        return $"[{identifier.Replace("]", "]]", StringComparison.Ordinal)}]";
    }

    private static void ValidateIdentifier(string identifier, string description)
    {
        if (string.IsNullOrWhiteSpace(identifier)
            || !IdentifierPattern().IsMatch(identifier)
            || identifier.Length > 128)
        {
            throw new ArgumentException(
                $"Invalid {description}: '{identifier}'.",
                nameof(identifier));
        }
    }

    private static string TableKey(VisualQueryTableReference table)
    {
        ValidateIdentifier(table.Schema, "schema name");
        ValidateIdentifier(table.Name, "table name");
        return $"{table.Schema}.{table.Name}";
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_$]*$", RegexOptions.CultureInvariant)]
    private static partial Regex IdentifierPattern();
}
