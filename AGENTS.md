# Repository instructions

- When implementing a React feature, read and follow `context/architecture/react-app-structure.md`.
- React feature implementations must follow that structure and use Vite to create the React application, Tailwind CSS for styling, and TanStack Query for server-state fetching, caching, synchronization, and mutations. Keep server state out of general client-state stores and represent server resources through TanStack Query hooks under feature `api/` and `hooks/` folders.
- Do not modify application code unless the user asks for application code changes.
- Preserve existing repository changes; do not overwrite or revert unrelated work.
