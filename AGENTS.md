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
