# Authentication and Authorization

## Purpose and user value

Provide secure local email/password sign-in, account recovery, and server-enforced access for the Admin, Analyst, and Viewer roles.

## Scope and behavior

- Accounts use a unique email address as the username. External identity providers are out of scope.
- An Admin creates accounts. The system generates a cryptographically secure temporary password containing 8–16 characters, shows it to the Admin once, and requires the user to replace it at first sign-in. Temporary passwords are never emailed or stored in plaintext.
- Passwords must contain 8–16 characters. Do not require specific character classes. Enforce the same policy for temporary, first-login, and recovery passwords.
- Hash passwords with ASP.NET Core Identity's adaptive password hasher. Persist only its encoded salted hash; do not store a separate hashing key. Store signing and email credentials in protected runtime configuration, never in source control.
- Sign-in accepts email and password. After successful first sign-in, require a password change before granting normal application access.
- Access tokens are signed JWTs with a 15-minute lifetime and remain in UI memory only. Use a rotating seven-day refresh token in a Secure, HttpOnly cookie. Revoke refresh tokens on logout, password changes, and account deactivation.
- Login locks the account for 15 minutes after five consecutive failures. Rate-limit sign-in and password-recovery requests.
- The Forgot password flow accepts an email address, always returns a non-enumerating confirmation, and sends a single-use reset link only when a matching account exists. Store only a hash of the reset token. Links expire after one hour. Expired, invalid, or used links explain that the link is no longer valid and direct the user to request a new one.
- Reset requires entering and confirming a compliant new password. A successful reset invalidates all refresh sessions and outstanding reset links; already-issued access tokens expire within 15 minutes.
- Email delivery uses an SMTP-backed sender abstraction with credentials supplied by protected runtime configuration.
- Bootstrap the initial Admin from secure environment/configuration values; never commit bootstrap credentials.
- Enforce authorization in the API, not only in the UI. Admins manage users and may use the SQL editor; Analysts build dashboards and may use the SQL editor only with explicit Admin authorization; Viewers may view dashboards only.

## Acceptance criteria

- An Admin can create a user and receive a one-time display of a generated 8–16 character temporary password; the account requires a password change on first sign-in.
- Password records contain only the encoded adaptive hash and never a plaintext password or separate hash key.
- Users can sign in with their email and current password; an account must change its temporary password before accessing protected application resources.
- Passwords outside the 8–16 character range are rejected without imposing character-class requirements.
- A user can request a password reset without revealing whether an email address is registered.
- A valid one-time reset link can be used within one hour; an expired, invalid, or reused link provides clear recovery guidance.
- Login lockout, request rate limits, refresh-token rotation, logout, and password-change revocation are enforced.
- API endpoints enforce the confirmed role and SQL-editor permission boundaries.

## Dependencies and operations

- The application database stores users, password hashes, failed-login state, refresh-token hashes, and password-reset-token hashes.
- ASP.NET Core Identity's password hasher and JWT bearer authentication provide password hashing and access-token validation.
- Production requires a securely provisioned JWT signing key, bootstrap Admin credentials when no active Admin exists, SMTP settings, an HTTPS reset-link URL, and HTTPS for the application.
- Dashboard sharing and detailed dashboard-level authorization remain outside this feature.

Runtime settings use `Authentication__SigningKey` (base64-encoded, at least 32 random bytes), `Authentication__PasswordResetUrl`, optional `Authentication__Issuer` and `Authentication__Audience`, `BootstrapAdmin__Email`, `BootstrapAdmin__DisplayName`, `BootstrapAdmin__Password`, and `Smtp__Host`, `Smtp__Port`, `Smtp__EnableSsl`, `Smtp__Username`, `Smtp__Password`, and `Smtp__From`. Supply these through protected configuration or environment variables, never committed settings files.
