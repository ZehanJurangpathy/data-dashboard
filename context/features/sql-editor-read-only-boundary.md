# SQL Editor and Read-Only Boundary

## Purpose and user value

Provide a separate SQL editor for complex queries while ensuring every SQL Server operation remains read-only for every user and query interface.

## Scope and behavior

- Admins and analysts explicitly authorized by an admin can use the SQL editor.
- Unauthorized analysts and viewers cannot use the SQL editor.
- Queries from the SQL editor are read-only, as are queries from the visual builder.
- SQL editor query results may be used as data for dashboard components.

## Acceptance criteria

- An admin and an explicitly authorized analyst can access the separate SQL editor.
- An unauthorized analyst and a viewer cannot access it.
- Queries from the SQL editor and visual builder cannot write to SQL Server, regardless of application role.
- The editor can produce query results for dashboard components.

## Dependencies

- The Admin, Analyst, and Viewer roles and explicit analyst authorization managed by admins.
- A configured SQL Server connection.
- Dashboard components that can use query results.

## Open questions

- Which combination of database credentials, SQL validation, and other controls will enforce read-only access?
- What maximum execution time, result size, and resource limits should apply?
