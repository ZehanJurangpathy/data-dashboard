# API Application Structure

## API project layout

API projects reside under `Api/`.

The solution is `Data.Dashboard.sln` and targets .NET 10.

```text
Api/
├── Data.Dashboard.Api/
├── Data.Dashboard.Application/
├── Data.Dashboard.Domain/
├── Data.Dashboard.Commands/
├── Data.Dashboard.Queries/
├── Data.Dashboard.Repositories/
├── Data.Dashboard.Api.Tests/
├── Data.Dashboard.Commands.Tests/
├── Data.Dashboard.Queries.Tests/
└── Data.Dashboard.Repositories.Tests/
```

## Projects

- `Data.Dashboard.Api`: .NET Core minimal API.
- `Data.Dashboard.Application`: application contracts and shared application behavior.
- `Data.Dashboard.Domain`: entities and domain rules.
- `Data.Dashboard.Commands`: write-side CQRS/MediatR class library.
- `Data.Dashboard.Queries`: read-side CQRS/MediatR class library.
- `Data.Dashboard.Repositories`: EF Core and Dapper repository logic.
- `Data.Dashboard.Api.Tests`: tests for the API project.
- `Data.Dashboard.Commands.Tests`: tests for the commands project.
- `Data.Dashboard.Queries.Tests`: tests for the queries project.
- `Data.Dashboard.Repositories.Tests`: tests for the repositories project.

## Technology and data access

- EF Core is used for the application's own Microsoft SQL Server database.
- Dapper executes read-only queries against dashboard-configured SQL Server databases.
- Visual Query Builder execution uses parameterized generated `SELECT` statements and read-only SQL Server database permissions. Its MVP does not add application-level SQL parsing or statement allowlisting.
- Future arbitrary-SQL workflows must define and implement additional SQL validation and allowlisting controls; database permissions remain the mandatory write boundary.
- Commands and Queries reference MediatR.
- The API registers and scans handlers from both the Commands and Queries assemblies.
- Scalar provides API documentation.
- Local email/password authentication uses ASP.NET Core Identity's password hasher, JWT bearer access tokens, and server-side authorization policies. Refresh and recovery credentials are stored as hashes; signing and email secrets come from protected runtime configuration.

Authentication and authorization requirements are documented in [the feature specification](../features/authentication-authorization.md).
