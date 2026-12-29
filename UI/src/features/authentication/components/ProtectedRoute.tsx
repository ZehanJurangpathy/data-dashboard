import type { PropsWithChildren } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useSession } from '../hooks/useAuth'

type ProtectedRouteProps = PropsWithChildren<{
  allowedRoles?: Array<'Viewer' | 'Analyst' | 'Admin'>
}>

export default function ProtectedRoute({ allowedRoles, children }: ProtectedRouteProps) {
  const session = useSession()
  const location = useLocation()

  if (session.isPending) {
    return (
      <main className="grid min-h-screen place-items-center px-4">
        <p className="text-sm text-slate-600">Restoring your session...</p>
      </main>
    )
  }

  if (session.isError) {
    return (
      <main className="grid min-h-screen place-items-center px-4">
        <div className="space-y-3 text-center">
          <p className="text-sm text-red-700">Unable to restore your session.</p>
          <button className="text-sm font-medium text-indigo-700 underline" onClick={() => void session.refetch()} type="button">
            Try again
          </button>
        </div>
      </main>
    )
  }

  if (!session.data) {
    return <Navigate replace state={{ from: location.pathname }} to="/login" />
  }

  if (allowedRoles && !allowedRoles.includes(session.data.role)) {
    return <Navigate replace to="/" />
  }

  if (session.data.mustChangePassword && location.pathname !== '/change-password') {
    return <Navigate replace to="/change-password" />
  }

  if (!session.data.mustChangePassword && location.pathname === '/change-password') {
    return <Navigate replace to="/" />
  }

  return children
}
