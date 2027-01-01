using Data.Dashboard.Application;
using Data.Dashboard.Repositories;

namespace Data.Dashboard.Repositories.Tests;

public class VisualQuerySqlBuilderTests
{
    [Fact]
    public void BuildSupportsSingleTableQueryWithoutJoins()
    {
        var definition = new VisualQueryDefinition(
            Guid.NewGuid(),
            new VisualQueryTableReference("dbo", "Orders"),
            [],
            [
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Id",
                    null,
                    null),
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Status",
                    null,
                    null)
            ],
            [],
            [],
            100);

        var generated = VisualQuerySqlBuilder.Build(definition);

        Assert.Contains("FROM [dbo].[Orders] AS [t0]", generated.Sql, StringComparison.Ordinal);
        Assert.DoesNotContain("JOIN", generated.Sql, StringComparison.Ordinal);
        Assert.Equal(["Id", "Status"], generated.OutputColumns);
    }

    [Fact]
    public void BuildCreatesParameterizedReadOnlySelectWithJoinFilterAndSort()
    {
        var definition = new VisualQueryDefinition(
            Guid.NewGuid(),
            new VisualQueryTableReference("dbo", "Orders"),
            [
                new VisualQueryJoin(
                    VisualQueryJoinType.Inner,
                    new VisualQueryTableReference("dbo", "Customers"),
                    new VisualQueryTableReference("dbo", "Orders"),
                    "CustomerId",
                    "Id")
            ],
            [
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Status",
                    "Status",
                    null),
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Id",
                    "OrderCount",
                    VisualQueryAggregate.Count)
            ],
            [
                new VisualQueryFilter(
                    new VisualQueryTableReference("dbo", "Customers"),
                    "Name",
                    VisualQueryFilterOperator.Contains,
                    ["North"])
            ],
            [
                new VisualQuerySort(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Status",
                    VisualQuerySortDirection.Descending)
            ],
            100);

        var generated = VisualQuerySqlBuilder.Build(definition);

        Assert.Contains("SELECT TOP (@__limit)", generated.Sql, StringComparison.Ordinal);
        Assert.Contains("INNER JOIN [dbo].[Customers]", generated.Sql, StringComparison.Ordinal);
        Assert.Contains(" WHERE ", generated.Sql, StringComparison.Ordinal);
        Assert.Contains(" LIKE @p0", generated.Sql, StringComparison.Ordinal);
        Assert.Contains("COUNT([t0].[Id])", generated.Sql, StringComparison.Ordinal);
        Assert.Contains(" GROUP BY [t0].[Status]", generated.Sql, StringComparison.Ordinal);
        Assert.Contains(" ORDER BY [t0].[Status] DESC", generated.Sql, StringComparison.Ordinal);
        Assert.Contains("Status", string.Join(",", generated.OutputColumns), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildSupportsRightJoinAndNullFilters()
    {
        var definition = new VisualQueryDefinition(
            Guid.NewGuid(),
            new VisualQueryTableReference("dbo", "Orders"),
            [
                new VisualQueryJoin(
                    VisualQueryJoinType.Right,
                    new VisualQueryTableReference("dbo", "Customers"),
                    new VisualQueryTableReference("dbo", "Orders"),
                    "CustomerId",
                    "Id")
            ],
            [
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Customers"),
                    "Name",
                    null,
                    null)
            ],
            [
                new VisualQueryFilter(
                    new VisualQueryTableReference("dbo", "Customers"),
                    "Region",
                    VisualQueryFilterOperator.IsNull,
                    null)
            ],
            [],
            10);

        var generated = VisualQuerySqlBuilder.Build(definition);

        Assert.Contains("RIGHT JOIN", generated.Sql, StringComparison.Ordinal);
        Assert.Contains("IS NULL", generated.Sql, StringComparison.Ordinal);
        Assert.StartsWith("SELECT TOP (@__limit)", generated.Sql, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildCapsPreviewRowLimitAtThirty()
    {
        var definition = new VisualQueryDefinition(
            Guid.NewGuid(),
            new VisualQueryTableReference("dbo", "Orders"),
            [],
            [
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Id",
                    null,
                    null)
            ],
            [],
            [],
            1000);

        var generated = VisualQuerySqlBuilder.Build(definition);

        Assert.Equal(30, generated.Parameters.Get<int>("@__limit"));
    }

    [Fact]
    public void BuildRejectsIdentifierInjection()
    {
        var definition = new VisualQueryDefinition(
            Guid.NewGuid(),
            new VisualQueryTableReference("dbo; DROP TABLE Users;--", "Orders"),
            [],
            [
                new VisualQueryColumn(
                    new VisualQueryTableReference("dbo", "Orders"),
                    "Id",
                    null,
                    null)
            ],
            [],
            [],
            10);

        Assert.Throws<ArgumentException>(() => VisualQuerySqlBuilder.Build(definition));
    }
}
