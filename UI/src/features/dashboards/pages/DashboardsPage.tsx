import { useNavigate } from 'react-router-dom'
import { useDeleteDashboard, useDashboards } from '../hooks/useDashboards'
import { useSession } from '../../authentication/hooks/useAuth'

export default function DashboardsPage() {
  const navigate = useNavigate()
  const session = useSession()
  const dashboards = useDashboards()
  const deleteDashboard = useDeleteDashboard()
  const canBuild = session.data?.role === 'Admin' || session.data?.role === 'Analyst'

  async function handleDelete(id: string, name: string) {
    if (!window.confirm(`Delete "${name}"? This action cannot be undone.`)) return
    await deleteDashboard.mutateAsync(id)
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Dashboards</h1>
          <p className="mt-1 text-sm text-slate-500">
            View and build data-backed dashboards.
          </p>
        </div>
        {canBuild && (
          <button
            className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
            onClick={() => navigate('/dashboards/create')}
            type="button"
          >
            Create dashboard
          </button>
        )}
      </header>

      {dashboards.isLoading && (
        <p className="rounded-xl border border-slate-200 bg-white px-4 py-8 text-sm text-slate-500">
          Loading dashboards...
        </p>
      )}
      {dashboards.isError && (
        <p className="rounded-xl border border-red-200 bg-red-50 px-4 py-8 text-sm text-red-700" role="alert">
          {dashboards.error.message}
        </p>
      )}
      {dashboards.isSuccess && dashboards.data.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white px-4 py-8 text-sm text-slate-500">
          No dashboards are available.
        </p>
      )}
      {dashboards.isSuccess && dashboards.data.length > 0 && (
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {dashboards.data.map((dashboard) => (
            <article className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm" key={dashboard.id}>
              <h2 className="font-semibold text-slate-900">{dashboard.name}</h2>
              <p className="mt-1 text-xs text-slate-500">
                {dashboard.components.length} component{dashboard.components.length === 1 ? '' : 's'}
              </p>
              <div className="mt-5 flex justify-end gap-2">
                <button
                  className="rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                  onClick={() => navigate(`/dashboards/${dashboard.id}`)}
                  type="button"
                >
                  Open
                </button>
                {dashboard.canEdit && (
                  <button
                    className="rounded-md border border-indigo-200 px-3 py-1.5 text-xs font-medium text-indigo-700 hover:bg-indigo-50"
                    onClick={() => navigate(`/dashboards/${dashboard.id}/edit`)}
                    type="button"
                  >
                    Edit
                  </button>
                )}
                {dashboard.canEdit && (
                  <button
                    className="rounded-md border border-red-200 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50"
                    disabled={deleteDashboard.isPending}
                    onClick={() => void handleDelete(dashboard.id, dashboard.name)}
                    type="button"
                  >
                    Delete
                  </button>
                )}
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  )
}
