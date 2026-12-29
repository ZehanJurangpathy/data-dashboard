# SQL Server Connection Management

## Purpose and user value

Let admins configure and manage SQL Server connections so analysts can select an approved connection when building data queries.

## Scope and behavior

- Admins can add and manage SQL Server connections by entering connection details.
- SQL Server username/password authentication and Windows integrated authentication are supported. Integrated authentication uses the API process/service identity.
- Connection strings are encrypted when stored in the application's database using a server-provisioned encryption key that is stored separately from the database.
- Admins can test a connection before saving it. SQL Server connections use TLS certificate validation and a read-only application intent.
- A connection can be disabled/archived and later re-enabled; it is not hard-deleted.
- The encryption key is stored separately by the server, not alongside the encrypted connection string in the application database.
- Analysts can choose a configured connection for query building.
- SQL Server accounts must be provisioned with read-only permissions. `ApplicationIntent=ReadOnly` is a routing hint, not a security boundary; query validation must also prevent writes in future query workflows.
- The application records meaningful security, user-administration, and connection-management actions in a durable audit trail visible to Admins. The shared audit facility is intended for future query and dashboard actions as those features are implemented.
- Audit events include actor, action, target, time, outcome, and minimal non-sensitive metadata. Passwords, tokens, raw connection strings, and other secrets are never recorded.

## Acceptance criteria

- An admin can enter connection details for a SQL Server connection.
- SQL password credentials and Windows integrated authentication can be configured; Windows authentication uses the API service identity.
- The Admin can test the connection before saving it.
- The stored connection string is encrypted with a server-provisioned key that is stored separately from the application's database; secrets are never returned by the API.
- A connection can be archived/disabled and re-enabled without deleting its record.
- An analyst can choose a configured connection when building a query.
- Configured SQL Server credentials have read-only permissions; application intent alone is not treated as write protection.
- Admins can review audited authentication, user-administration, and connection-management activity. Audit entries identify actor, action, target, time, and outcome without storing credentials or tokens.

## Dependencies

- An Admin role to manage connections.
- SQL Server connection details entered by an admin.
- Server-held encryption key stored separately from the application's database.
- SQL Server logins provisioned with read-only database permissions.
- A shared audit facility for authentication, user administration, and connection-management actions.

## Open questions

- Which SQL Server authentication methods, connection options, and network configurations must be supported?
- What audit-event retention period, export, backup, and cleanup policy is required?
- Which controls beyond read-only database credentials and future SQL validation are needed to enforce the read-only boundary?
