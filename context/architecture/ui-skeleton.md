# UI Skeleton Specification

## Purpose

Define the application-level foundation and shared shell for the React UI. The UI skeleton is application infrastructure, not a product feature. It provides the structure and placeholder navigation needed for later feature work without implementing product workflows.

## Goals

- Establish the Vite-based React application foundation and Tailwind CSS styling setup.
- Compose the application entry, routing placeholder, and app-level providers, including TanStack Query.
- Provide a responsive shared navigation and header layout with reusable shell components.
- Keep application infrastructure separate from product-feature ownership.

## In scope

- The Vite application foundation and Tailwind CSS setup.
- The application entry point and application composition.
- A React Router application router, placeholder route content, and routing structure.
- App-level providers, including TanStack Query for server state.
- A responsive shared navigation/header layout and reusable shell components.

## Out of scope

- Dashboard creation, editing, visualization, or data workflows.
- SQL Server connection setup, query building, and SQL editor workflows.
- Authentication, authorization flows, or identity integration.
- Choosing a design system, visual theme, or detailed interaction design.
- Deployment, hosting, or other operational setup.
- Creating a product feature such as `src/features/ui-shell/`.

## Structural guidance

Follow `context/architecture/react-app-structure.md`:

- Keep application composition, the React Router app router, and app-level provider wiring in `src/app/`.
- Keep the shared navigation/header shell in `src/layouts/`.
- Put reusable shell components in `src/components/`.
- Keep the application entry point in `src/main.tsx`.
- Do not create `src/features/ui-shell/`; the shell is shared application infrastructure, not a product feature.
- Use Tailwind CSS for styling and TanStack Query for server-state responsibilities as specified in the architecture guide.

## Expected behavior

- The application starts through its defined entry point and composes app-level providers and routing.
- The React Router app router can render placeholder route content without implementing dashboard, connection, or other product workflows.
- Shared navigation and header layout remain usable across responsive viewport sizes; specific breakpoints and visual details are not prescribed here.
- Reusable shell components can be composed by application layouts without introducing product-specific behavior.
- TanStack Query is available through app-level provider composition for later feature use; feature server resources remain owned by their feature `api/` and `hooks/` folders.

## Acceptance criteria

- The UI foundation follows the documented React application structure and uses Vite.
- Tailwind CSS is established for application styling.
- The app entry and composition reside in `src/app/` and `src/main.tsx` as appropriate to the architecture.
- App-level provider composition includes TanStack Query.
- React Router is used as the app router and renders placeholder route content.
- A responsive shared navigation/header layout is provided using `src/layouts/` and reusable components in `src/components/`.
- No `src/features/ui-shell/` is created, and no dashboard or connection workflows are implemented as part of the skeleton.

## Open questions

- What route conventions should be used with React Router?
- What navigation items, labels, and information architecture should the shared shell expose?
- What visual design, component styling, and responsive breakpoints should be adopted?
- What should placeholder routes display before product features are implemented?
- How should authentication and authorization integrate with the application shell when those requirements are defined?
