# React Application Structure

## Source layout

```text
src
├── app/
├── layouts/
├── components/
├── features/
├── hooks/
├── lib/
├── utils/
└── main.tsx
```

Each feature under `src/features/` follows this structure:

```text
<featurename>/
├── api/
├── components/
├── hooks/
├── pages/
├── types/
└── index.ts
```

## Ownership and placement

Feature folders are source-level ownership boundaries for code specific to a feature; they are not runtime, deployment, or security boundaries. Keep feature-specific API access, UI, hooks, pages, and types in that feature's corresponding folders. Put code shared across features in the appropriate top-level `src/` folder rather than coupling features to one another. Use `index.ts` as the feature's public entry point. Keep app-wide setup and composition in `app/`, shared layouts in `layouts/`, reusable components in `components/`, shared hooks in `hooks/`, shared libraries in `lib/`, general helpers in `utils/`, and the application entry point in `main.tsx`.

## Technology and conventions

- Create the React application with Vite.
- Use Tailwind CSS for styling.
- Use TanStack Query for server-state fetching, caching, synchronization, and mutations.
- Keep server state out of general client-state stores. Represent server resources through TanStack Query hooks under feature `api/` and `hooks/` folders.
- Treat Vite, Tailwind CSS, and TanStack Query setup choices as implementation conventions. This document does not call for creating application code or installing dependencies.
