# SQL Server Connection Management

## Purpose and user value

Let admins configure and manage SQL Server connections so analysts can select an approved connection when building data queries.

## Scope and behavior

- Admins can add and manage SQL Server connections by entering connection details.
- Connection strings are encrypted when stored in the application's database.
- The encryption key is stored separately by the server, not alongside the encrypted connection string in the application database.
- Analysts can choose a configured connection for query building.
- SQL Server access remains read-only for every connection and user.

## Acceptance criteria

- An admin can enter connection details for a SQL Server connection.
- The stored connection string is encrypted, and its encryption key is stored separately by the server.
- An analyst can choose a configured connection when building a query.
- The connection does not permit write access to SQL Server.

## Dependencies

- An Admin role to manage connections.
- SQL Server connection details entered by an admin.
- Server-held encryption key stored separately from the application's database.

## Open questions

- Which SQL Server authentication methods, connection options, and network configurations must be supported?
- Which controls, in combination with database credentials, will enforce read-only access?
