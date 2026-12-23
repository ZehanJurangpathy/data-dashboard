# Visual Query Builder

## Purpose and user value

Allow analysts to create data queries through visual selection and configuration without requiring them to write SQL.

## Scope and behavior

- Analysts can select tables and columns from a configured SQL Server connection.
- The builder supports table joins, row filters, sorting, grouping and aggregation, and a result-size limit.
- Queries from the visual builder use read-only SQL Server access.
- Query results may be used as data for dashboard components.

## Acceptance criteria

- An analyst can select tables and columns and configure joins, row filters, sorting, grouping or aggregation, and a result-size limit.
- The analyst can use the resulting data to create dashboard components.
- The query cannot write to SQL Server.

## Dependencies

- A configured SQL Server connection that an analyst can select.
- Dashboard components that can use query results as data.
- The read-only boundary that applies to all SQL Server queries.

## Open questions

- What maximum execution time, result size, and resource limits should apply?
- Which filter controls and value types are needed for queries?
