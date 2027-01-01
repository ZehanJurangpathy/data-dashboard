# Product Requirements: SQL Server Dashboard Builder

## Product summary

An application for business analysts to connect to Microsoft SQL Server and build, save, reopen, and share data-driven dashboards. The MVP centers on a visual table-and-column query builder, with an optional SQL editor for administrators and explicitly authorized analysts. All SQL Server access is read-only.

## Target users and roles

| Role | Responsibilities and access |
|---|---|
| Admin | Manage SQL Server connections and application users. May use the SQL editor. |
| Analyst | Build dashboards and share them. May use the SQL editor only when explicitly authorized by an admin. |
| Viewer | View dashboards only. |

## Goals

- Connect to Microsoft SQL Server using connection details entered by an admin.
- Let analysts create data queries through visual selection and configuration, without requiring SQL.
- Support a separate SQL editor for admins and explicitly authorized analysts who need complex queries.
- Enable users to compose multiple visual components into dashboards, save and reopen them, and interact with their data.
- Keep every SQL Server connection and operation read-only, regardless of application role.

## Non-goals for the MVP

- Scheduled data refresh and scheduled email delivery.
- Write access to SQL Server data.
- Choosing an application hosting or deployment model; this remains undecided.

## User journeys

### 1. Admin configures access

1. An admin enters SQL Server connection details.
2. The application stores the connection string encrypted in its own database, with the encryption key stored separately by the server.
3. The admin manages application users and their roles, including explicitly authorizing analysts to use the SQL editor where needed.

### 2. Analyst builds a dashboard visually

1. An analyst chooses a configured SQL Server connection.
2. The analyst selects tables and columns, joins tables, filters rows, sorts results, groups or aggregates data, and limits result size.
3. The analyst creates one or more dashboard components from the query results and arranges them on a dashboard.
4. The analyst saves the dashboard and can reopen and share it.

### 3. Authorized user writes a complex query

1. An admin or explicitly authorized analyst opens the separate SQL editor.
2. The user enters a complex SQL query in the editor.
3. The query executes with read-only access; viewers cannot use the SQL editor.

### 4. Viewer explores a dashboard

1. A viewer opens a dashboard, causing its data to refresh.
2. The viewer adjusts interactive filters that affect multiple components, or clicks chart values to drill into detail.
3. The viewer may manually refresh the dashboard.
4. The viewer cannot edit or build dashboards.

## Functional requirements

### Connections and users

- Admins can add and manage SQL Server connections by entering connection details.
- Connection strings are encrypted when stored in the application's own database. The encryption key is stored separately by the server.
- Admins can manage application users and assign the Admin, Analyst, and Viewer roles.
- Admins can explicitly authorize individual analysts to use the SQL editor.
- Authentication and password recovery follow [Authentication and Authorization](features/authentication-authorization.md), including first-login password changes and role-based API enforcement.

### Query building

- The visual query builder lets analysts select tables and columns.
- It supports Inner, Left, and Right table joins; equality, inequality, `IN`, contains, starts-with, null/not-null, and comparable-value filters; sorting; grouping and Count/Sum/Average/Minimum/Maximum aggregation; and a result-size limit.
- Saved reusable query definitions can provide data to dashboard components.
- Saved-query names are unique case-insensitively; duplicate names are rejected when creating or renaming a query.
- Query previews return no more than 30 rows and use a 30-second execution timeout.
- A separate SQL editor supports complex SQL and is available only to admins and explicitly authorized analysts.
- The visual builder and SQL editor may be used to produce data for dashboard components.
- SQL Server access is strictly read-only for every connection and every application user. The Visual Query Builder MVP relies on read-only SQL Server database permissions; `ApplicationIntent=ReadOnly` is routing guidance, not a write boundary.

### Dashboards and data exploration

- Users can arrange several components on one dashboard and save and reopen dashboards.
- MVP component types are:
  - Table
  - Bar chart
  - Line chart
  - Pie or donut chart
  - Single-value KPI/card
  - Area chart
  - Scatter plot
- Users can apply interactive filters that affect multiple components on a dashboard.
- Users can click chart values to drill into detail.
- Users can export data or dashboard results.
- Dashboard data refreshes when a user opens a dashboard or manually requests a refresh. Scheduled refresh and scheduled email delivery are not part of the confirmed MVP.

### Role boundaries

- Admins manage connections and users and may use the SQL editor.
- Analysts build and share dashboards. SQL editor access is conditional on explicit authorization.
- Viewers can view dashboards only and cannot build dashboards or use the SQL editor.

### Audit trail

- The application records meaningful security, administrative, and data-access actions so administrators can determine who performed an action, what they did, what target it affected, when it occurred, and whether it succeeded.
- The audit trail covers authentication, user administration, and connection management initially, and is extended to query and dashboard workflows as those features are implemented.
- Audit events must not contain passwords, tokens, raw connection strings, or other secrets. Audit history is available only to Admins.
- Audit retention and cleanup requirements remain undecided.

## Security and data handling requirements

- All connections and queries to SQL Server must be read-only for all users, including admins.
- The application must store connection strings encrypted in its own database.
- The encryption key must be stored separately by the server, not alongside the encrypted connection string in the application database.
- SQL editor access must be restricted to admins and analysts explicitly authorized to use it.
- Viewer access is limited to viewing dashboards.
- Password hashes, reset tokens, and refresh tokens must be protected as specified in the authentication feature; signing keys and service credentials are provisioned outside source control.

## Acceptance criteria

- An admin can enter connection details for a SQL Server connection, and the connection string is stored encrypted in the application's database with the encryption key stored separately by the server.
- Admins can manage users; the application supports Admin, Analyst, and Viewer roles and an explicit authorization for analyst SQL-editor access. User authentication and recovery follow the [authentication feature](features/authentication-authorization.md).
- An analyst can build a query visually using tables and columns, joins, filters, sorting, grouping/aggregation, and a result-size limit.
- A Visual Query Builder query can be saved, reopened, updated, previewed, and reused as a dashboard-component data source.
- Visual Query Builder previews are limited to 30 rows and 30 seconds.
- Saved-query names cannot duplicate an existing name, regardless of letter casing.
- Visual Query Builder joins support Inner, Left, and Right; filter operators include equality, inequality, `IN`, contains, starts-with, null/not-null, and comparable-value comparisons.
- An admin and an explicitly authorized analyst can access the separate SQL editor; an unauthorized analyst and a viewer cannot.
- Queries from every role and query interface cannot write to SQL Server.
- Users can create a dashboard with multiple supported component types, arrange the components, save the dashboard, and reopen it.
- A dashboard can apply interactive filters across multiple components, and a user can drill into detail by clicking chart values.
- A user can export data or dashboard results.
- Opening a dashboard and manually requesting refresh update its data; no scheduled refresh or scheduled email delivery is required for the MVP.
- A viewer can view dashboards but cannot build or edit them.
- An Admin can review audit events for meaningful authentication, user-administration, and connection-management actions, including actor, action, target, timestamp, and outcome; secrets are not present in the audit history.

## Open questions

The following details are not decided by the confirmed MVP requirements and must be resolved separately:

- **Hosting and deployment:** Where and how will the application be hosted and deployed?
- **Connection setup details:** Which SQL Server authentication methods, connection options, and network configurations must be supported?
- **Read-only enforcement:** The Visual Query Builder MVP uses read-only SQL Server database permissions and parameterized generated `SELECT` statements; application-level SQL validation and allowlisting remain to be defined for the future SQL editor.
- **Dashboard sharing:** What does sharing mean (for example, named users, groups, or broader access), and who can change or revoke it?
- **Export permissions:** Which roles may export data or dashboard results?
- **Dashboard editing permissions:** Can multiple analysts edit a shared dashboard, and what happens when changes overlap?
- **Query and result limits:** The Visual Query Builder MVP confirms 30 preview rows and a 30-second execution timeout. Broader dashboard-result limits remain undecided.
- **Filter behavior:** Which filter controls and value types are needed, and how should filters be configured and propagated across components?
- **Drill-down behavior:** What detail fields, navigation, and result presentation should a chart-value click expose?
- **Export details:** Which file formats, component selections, and dashboard-result representations should exports support?
- **Refresh semantics:** Should dashboard data be cached, and what user feedback is needed for slow or failed refreshes?
- **Dashboard presentation:** Which layout, responsive behavior, and chart configuration options are required?
- **Audit and operations:** What audit events, monitoring, backup, retention, and recovery requirements apply?
