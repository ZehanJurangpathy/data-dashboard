# data-dashboard

## Project summary

Data Dashboard is a dashboard builder for business analysts working with Microsoft SQL Server. Analysts can build queries visually, while admins and analysts explicitly authorized by an admin can use the optional SQL editor. All database access is read-only. Role-based permissions support dashboard viewing, building, and sharing; dashboards can combine interactive tables, charts, and KPI cards, with filters, drill-down, and on-demand refresh when opened or manually requested. Hosting and deployment remain undecided.

## Authentication setup

The API uses local email/password authentication. In Development it creates a new, in-memory JWT signing key on each start; configure `BootstrapAdmin__Email` and `BootstrapAdmin__Password` (8–16 characters) through protected local configuration to create the initial Admin account. The Admin must change that password at first sign-in.

Run `.\start-app.ps1` to launch the API at `http://localhost:5000` and the Vite UI at `http://127.0.0.1:5173`; the script points the Vite `/api` proxy at that API port, waits for both services to be ready, and prints captured startup errors if either exits. The ports can be changed when defaults are occupied, for example `.\start-app.ps1 -ApiPort 5500 -UiPort 5573`. If another Vite server for this same UI project is already running, stop it before starting a second one; when you intentionally need concurrent servers, use a different UI port and add `-BypassViteLock`. If you start the API with `dotnet run` using its `http` launch profile, it listens on `http://localhost:5168`, which is the Vite proxy's default. For any other API URL, set `VITE_API_PROXY_TARGET` to the API origin before starting Vite. Browser requests intentionally use the UI origin (`/api/...`); Vite forwards them to the API. Run `npm run test:proxy` from `UI/` to verify that forwarding.

Outside Development, provision `Authentication__SigningKey` as a base64-encoded random key of at least 32 bytes, `Authentication__PasswordResetUrl` as the absolute HTTPS UI reset URL, SMTP settings (`Smtp__Host`, `Smtp__Port`, `Smtp__EnableSsl`, `Smtp__Username`, `Smtp__Password`, and `Smtp__From`), and bootstrap Admin credentials when the database has no active Admin. Keep all secrets in a managed secret store or environment variables, never in the repository. See [the authentication feature specification](context/features/authentication-authorization.md) for all behavior and configuration details.

Provision `Connections__EncryptionKey` as a base64-encoded random 32-byte key through protected runtime configuration in every environment, separately from the application database. The API fails to start if the key is absent or invalid; keep it stable and backed up because losing it makes saved SQL Server credentials unrecoverable. Configure SQL Server logins with read-only database permissions: `ApplicationIntent=ReadOnly` is not a write-protection boundary. Windows integrated connections use the API process/service identity.

For local Development, store the key with .NET User Secrets (not in `appsettings.Development.json`): `dotnet user-secrets set "Connections:EncryptionKey" "<base64-32-byte-key>" --project Api/Data.Dashboard.Api/Data.Dashboard.Api.csproj`. User Secrets are loaded by the API in the Development environment and are kept outside the repository.

Connection tests trust the SQL Server certificate by default in Development to support local servers with untrusted certificates. To require a trusted certificate while testing, run `dotnet user-secrets set "Connections:TrustServerCertificate" "false" --project Api/Data.Dashboard.Api/Data.Dashboard.Api.csproj`. This setting is only honored in Development; other environments always validate the server certificate.
