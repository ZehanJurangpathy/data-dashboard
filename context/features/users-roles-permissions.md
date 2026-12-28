# Users, Roles, and Permissions

## Purpose and user value

Give admins, analysts, and viewers distinct access appropriate to their responsibilities, including explicit control over SQL editor access.

## Scope and behavior

- Admins can manage application users and assign the Admin, Analyst, or Viewer role.
- Admins manage connections and users and may use the SQL editor.
- Analysts build and share dashboards. An analyst may use the SQL editor only when explicitly authorized by an admin.
- Viewers can view dashboards only; they cannot build dashboards or use the SQL editor.
- Authentication, first-login password changes, and password recovery follow [Authentication and Authorization](authentication-authorization.md).
- Sharing scope and the detailed rules for dashboard access are not defined by the confirmed MVP.

## Acceptance criteria

- Admins can manage users and assign the three supported roles.
- An admin can explicitly authorize an analyst to use the SQL editor.
- Admins and explicitly authorized analysts can access the SQL editor; unauthorized analysts and viewers cannot.
- Viewers can view dashboards but cannot build or edit them.

## Dependencies

- An Admin role for user, role, and SQL editor authorization management.
- The SQL editor's authorization rules.
- Dashboard capabilities that apply the confirmed role boundaries.

## Open questions

- What does dashboard sharing mean, who can change or revoke it, and how is access assigned?
- Can multiple analysts edit a shared dashboard, and what happens when changes overlap?
- Which roles may export data or dashboard results?
