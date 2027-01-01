# Visual Query Builder

## Purpose and user value

Allow analysts to create data queries through visual selection and configuration without requiring them to write SQL.

## Scope and behavior

- Clicking the Query Builder menu opens a table of saved queries with Edit and Delete actions for each query.
- The table has a Create Query button above it. Clicking it opens the query-builder page for a new query.
- Clicking Edit opens the query-builder page populated with the selected query's definition.
- Deleting a saved query requires a warning/confirmation first. Once dashboard graph persistence exists, confirming deletion must also delete any graph that references that query.
- Admins and Analysts can open the visual query builder and choose an enabled configured SQL Server connection.
- The builder browses SQL Server schemas, tables, views, and columns from the selected connection.
- Schema enumeration is limited to metadata visible to the configured SQL Server login; connection setup must grant the required metadata visibility for intended tables and views.
- Analysts can build queries from a single base table without adding joins. Joins are optional; when needed, the builder supports Inner, Left, and Right joins.
- Analysts can select tables and columns, add row filters, sort results, group rows, aggregate values, and limit result size.
- Filters support equality, inequality, `IN`, contains, starts-with, null/not-null, and numeric or comparable-value comparisons.
- Aggregations support Count, Sum, Average, Minimum, and Maximum.
- Preview execution returns at most 30 rows and stops after 30 seconds.
- Saved reusable queries are stored in the application database and do not store SQL Server credentials or raw connection strings.
- Saved-query names are unique case-insensitively; duplicate names are rejected when creating or renaming a query.
- Saved query definitions may be used as data sources for dashboard components.
- Queries from the visual builder are generated as parameterized read-only `SELECT` statements. Read-only execution in this MVP depends on read-only SQL Server database permissions; the API does not provide application-level SQL parsing or a statement allowlist.
- Viewers cannot open or execute the visual query builder.

## Acceptance criteria

- An Admin or Analyst can browse schemas, tables, views, and columns from an enabled configured connection.
- An Admin or Analyst can select tables and columns and configure Inner, Left, or Right joins.
- An Admin or Analyst can preview and save a query using only its base table, with no join configured.
- The builder supports the confirmed filter operators, sorting, grouping, Count/Sum/Average/Minimum/Maximum, and a result limit.
- Preview results are capped at 30 rows and timed out after 30 seconds.
- A user can save, reopen, update, and delete a reusable query definition.
- A user cannot create or rename a saved query to a name already in use, regardless of letter casing.
- The Query Builder menu opens a table of saved queries with Create Query, Edit, and Delete actions; creating and editing navigate to the query-builder page, with existing query data loaded for editing.
- Before deleting a query, the user sees a warning/confirmation. Confirming deletes the query. Cascading deletion of graphs is deferred until dashboard graph persistence exists.
- A saved query can supply data to a dashboard component.
- Database-permission controls prevent writes. `ApplicationIntent=ReadOnly` remains routing guidance, not a write boundary.
- A Viewer cannot open or execute the visual query builder.

## Dependencies

- A configured SQL Server connection that an analyst can select.
- Dashboard components that can use query results as data.
- A read-only SQL Server login and database permissions.
- Dapper-backed read-only query execution for dashboard-configured SQL Server databases.
- EF Core for storing reusable query definitions in the application database.
- Shared audit recording for preview, save, update, delete, and execution outcomes.

## API and storage behavior

- Connection, schema, preview, and saved-query endpoints require the `ConnectionUseAccess` or equivalent Admin/Analyst policy.
- Query definitions use normalized application models rather than a raw arbitrary SQL body.
- Filter values must be parameterized. SQL identifiers must be validated against discovered schema metadata before query generation.
- Query previews and saved-query executions use Dapper with a 30-row limit and a 30-second command timeout.
- Saved query definitions must reference an active or archived connection by identifier; execution is allowed only for enabled connections.
- Audit metadata must contain the connection identifier, query identifier, operation, result counts, and outcome. It must not contain raw filter values, SQL text, passwords, tokens, or connection strings.

## Open questions

- Graph cascade deletion requires dashboard graph persistence, which is not yet implemented.
- ~~What maximum execution time, result size, and resource limits should apply?~~ Confirmed: 30 preview rows and 30-second execution timeout.
- ~~Which filter controls and value types are needed for queries?~~ Confirmed: equality, inequality, `IN`, contains, starts-with, null/not-null, and comparable-value comparisons.
- ~~Which join types are supported?~~ Confirmed: Inner, Left, and Right.
- ~~How are read-only queries enforced?~~ Confirmed for the MVP: read-only SQL Server database permissions. No application-level parser or allowlist is included in this feature.
