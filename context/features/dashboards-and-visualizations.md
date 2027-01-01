# Dashboards and Visualization Types

## Purpose and user value

Let users compose query results into dashboards they can arrange, save, reopen, and share.

## Scope and behavior

- Users can arrange several components on one dashboard and save and reopen the dashboard.
- Dashboard add/edit mode provides a 12-column visual grid workspace.
- Components can be dragged by their card handle and placed anywhere in the grid.
- Components can be resized with drag handles. Width and height snap to grid units.
- Component position and size are stored as `x`, `y`, `width`, and `height` values.
- Dragging and resizing keep components within the grid and prevent them from overlapping another component.
- Existing component positions and sizes are restored when a dashboard is edited.
- The dashboard detail view presents components using their saved grid positions and sizes.
- Confirmed MVP component types are:
  - Table
  - Bar chart
  - Line chart
  - Pie or donut chart
  - Single-value KPI/card
  - Area chart
  - Scatter plot
- The visual query builder and SQL editor can produce data for dashboard components.
- Analysts build and share dashboards. Viewers can view dashboards but cannot build or edit them.

## Acceptance criteria

- A dashboard can contain multiple supported component types.
- Users can arrange components, save the dashboard, and reopen it.
- Analysts can build and share dashboards.
- Viewers can view dashboards but cannot build or edit them.

## Dependencies

- Data produced by the visual query builder or SQL editor.
- Role boundaries for dashboard building and viewing.

## Open questions

- What does dashboard sharing mean, and who can change or revoke sharing?
- Can multiple analysts edit a shared dashboard, and what happens when changes overlap?
- Which layout, responsive behavior, and chart configuration options are required?
- Which roles beyond Analysts may create or edit dashboards?
