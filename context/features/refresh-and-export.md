# Refresh and Export

## Purpose and user value

Keep dashboard data current when users open or manually refresh a dashboard, and let users export data or dashboard results.

## Scope and behavior

- Dashboard data refreshes when a user opens a dashboard.
- A user can manually request a dashboard refresh.
- Users can export data or dashboard results.
- Scheduled refresh and scheduled email delivery are not part of the confirmed MVP.
- Export permissions, formats, and the behavior of slow or failed refreshes are not specified.

## Acceptance criteria

- Opening a dashboard updates its data.
- A user can manually request a refresh that updates dashboard data.
- A user can export data or dashboard results.
- No scheduled refresh or scheduled email delivery is required for the MVP.

## Dependencies

- A saved dashboard with data-backed components.
- Data from a configured SQL Server connection using read-only access.

## Open questions

- Which roles may export data or dashboard results?
- Which file formats, component selections, and dashboard-result representations should exports support?
- Should dashboard data be cached, and what user feedback is needed for slow or failed refreshes?
