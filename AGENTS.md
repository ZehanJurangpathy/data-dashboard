# Repository instructions

- When implementing a React feature, read and follow `context/architecture/react-app-structure.md`.
- React feature implementations must follow that structure and use Vite to create the React application, Tailwind CSS for styling, and TanStack Query for server-state fetching, caching, synchronization, and mutations. Keep server state out of general client-state stores and represent server resources through TanStack Query hooks under feature `api/` and `hooks/` folders.
- Before implementing API code, read and follow `context/architecture/api-app-structure.md`.
- The API solution resides under `Api/` and uses .NET 10 Clean Architecture with CQRS/MediatR. Keep project boundaries and references as documented.
- Use EF Core for the application's own database and Dapper for read-only queries against dashboard-configured SQL Server databases.
- Record meaningful security, administrative, and data-access actions through the shared audit facility. Include actor, action, target, time, and outcome; never record passwords, tokens, raw connection strings, or other secrets.
- Never push implementation changes directly to `main`.
- Before feature implementation, create a new branch named `<featurename>-<short-description>` (for example, `connections-read-only-config`) rather than committing to `main`.
- Complete and verify the implementation on that branch.
- Raise a pull request targeting `main` and do not merge unless the user explicitly requests merging.
- Do not modify application code unless the user asks for application code changes.
- Preserve existing repository changes; do not overwrite or revert unrelated work.

## Visual Query Builder implementation

- Implement reusable queries with .NET 10 Clean Architecture and CQRS/MediatR:
  - Domain entities and rules live in `Data.Dashboard.Domain`.
  - Application contracts live in `Data.Dashboard.Application`.
  - Write handlers live in `Data.Dashboard.Commands`.
  - Read handlers live in `Data.Dashboard.Queries`.
  - EF Core application-database access and Dapper dashboard-database access live in `Data.Dashboard.Repositories`.
- Keep server state in TanStack Query hooks under `UI/src/features/query-builder/api/` and `hooks/`; do not add reusable query/server resource state to general client-state stores.
- Use the existing React feature structure, Vite, Tailwind CSS, TanStack Query, and role-aware routing conventions.
- Restrict the Visual Query Builder to Admin and Analyst roles. Viewers must not browse connections, preview queries, or manage saved queries.
- Generate parameterized `SELECT` statements only. Validate discovered table, view, and column identifiers before generating SQL.
- Support Inner, Left, and Right joins; equality, inequality, `IN`, contains, starts-with, null/not-null, and comparison filters; sorting; grouping; Count, Sum, Average, Minimum, and Maximum; and result limits.
- Limit previews to 30 rows and 30 seconds. Saved-query execution must apply the same MVP preview/resource defaults unless a later documented feature changes them.
- Saved-query names must be unique case-insensitively; reject duplicate names when creating or renaming a query.
- Rely on SQL Server read-only database permissions for write protection. `ApplicationIntent=ReadOnly` is not a write boundary. Do not implement an application SQL parser or allowlist unless a separate SQL-editor specification requires it.
- Never store or audit raw connection strings, passwords, reset tokens, access tokens, SQL filter values, or raw query SQL. Audit preview/save/update/delete/execution actions with actor, target, time, outcome, and minimal non-sensitive metadata.
- Add focused API/repository tests for authorization, 30-row and 30-second limits, join/filter SQL generation, saved-query behavior, and read-only database access.
- Verify the implementation on `visual-query-builder-mvp`; run relevant tests and builds before raising a PR targeting `main`. Do not merge unless the user explicitly requests it.
