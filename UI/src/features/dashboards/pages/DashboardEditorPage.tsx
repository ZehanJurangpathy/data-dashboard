import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { useSavedQueries } from '../../query-builder/hooks/useQueryBuilder'
import {
  useCreateDashboard,
  useDashboard,
  useSharableUsers,
  useUpdateDashboard,
} from '../hooks/useDashboards'
import type {
  DashboardComponentRequest,
  DashboardComponentType,
  DashboardShareRequest,
} from '../types/dashboards'

const componentTypes: DashboardComponentType[] = [
  'Table',
  'Bar',
  'Line',
  'Pie',
  'Kpi',
  'Area',
  'Scatter',
]

export default function DashboardEditorPage() {
  const { dashboardId } = useParams()
  const navigate = useNavigate()
  const existing = useDashboard(dashboardId)
  const savedQueries = useSavedQueries()
  const sharableUsers = useSharableUsers()
  const createDashboard = useCreateDashboard()
  const updateDashboard = useUpdateDashboard()

  const [name, setName] = useState('')
  const [components, setComponents] = useState<DashboardComponentRequest[]>([])
  const [shares, setShares] = useState<DashboardShareRequest[]>([])
  const [selectedUserId, setSelectedUserId] = useState('')
  const [selectedCanEdit, setSelectedCanEdit] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!existing.data) return
    setName(existing.data.name)
    setComponents(existing.data.components.map((component) => ({
      id: component.id,
      savedQueryId: component.savedQueryId,
      type: component.type,
      title: component.title,
      x: component.x,
      y: component.y,
      width: component.width,
      height: component.height,
      configuration: component.configuration,
    })))
    setShares(existing.data.shares.map((share) => ({
      userId: share.userId,
      canEdit: share.canEdit,
    })))
  }, [existing.data])

  async function handleSave() {
    setError('')
    try {
      const request = { name, components, shares }
      const saved = dashboardId
        ? await updateDashboard.mutateAsync({ id: dashboardId, request })
        : await createDashboard.mutateAsync(request)
      navigate(`/dashboards/${saved.id}`)
    } catch (saveError) {
      setError((saveError as Error).message)
    }
  }

  function addComponent() {
    if (!savedQueries.data?.[0]) return
    setComponents((current) => [
      ...current,
      {
        savedQueryId: savedQueries.data![0].id,
        type: 'Table',
        title: 'New component',
        x: 0,
        y: current.length,
        width: 6,
        height: 2,
        configuration: {},
      },
    ])
  }

  function updateComponent(index: number, patch: Partial<DashboardComponentRequest>) {
    setComponents((current) => current.map((component, componentIndex) =>
      componentIndex === index ? { ...component, ...patch } : component))
  }

  function addShare() {
    if (!selectedUserId) return
    setShares((current) => [
      ...current.filter((share) => share.userId !== selectedUserId),
      { userId: selectedUserId, canEdit: selectedCanEdit },
    ])
  }

  if (dashboardId && existing.isLoading) {
    return <p className="text-sm text-slate-500">Loading dashboard...</p>
  }
  if (dashboardId && existing.isError) {
    return <p className="text-sm text-red-700" role="alert">{existing.error.message}</p>
  }

  return (
    <div className="space-y-6">
      <header>
        <h1 className="text-2xl font-semibold text-slate-900">
          {dashboardId ? 'Edit dashboard' : 'Create dashboard'}
        </h1>
      </header>

      {error && <p className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700" role="alert">{error}</p>}

      <div className="grid gap-6 lg:grid-cols-[240px_minmax(0,1fr)]">
        <aside className="space-y-5 rounded-xl border border-slate-200 bg-white p-4">
          <label className="block text-sm font-medium text-slate-700">
            Dashboard name
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
              onChange={(event) => setName(event.target.value)}
              value={name}
            />
          </label>

          <div className="space-y-2">
            <h2 className="text-sm font-semibold text-slate-900">Components</h2>
            <button
              className="w-full rounded-lg border border-indigo-200 px-3 py-2 text-sm font-medium text-indigo-700 hover:bg-indigo-50 disabled:opacity-50"
              disabled={!savedQueries.data?.length}
              onClick={addComponent}
              type="button"
            >
              Add component
            </button>
          </div>

          <div className="space-y-2">
            <h2 className="text-sm font-semibold text-slate-900">Named sharing</h2>
            <select
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
              onChange={(event) => setSelectedUserId(event.target.value)}
              value={selectedUserId}
            >
              <option value="">Select user</option>
              {sharableUsers.data?.filter((user) => user.isActive).map((user) => (
                <option key={user.id} value={user.id}>
                  {user.displayName} ({user.email})
                </option>
              ))}
            </select>
            <label className="flex items-center gap-2 text-xs text-slate-600">
              <input
                checked={selectedCanEdit}
                onChange={(event) => setSelectedCanEdit(event.target.checked)}
                type="checkbox"
              />
              Allow editing
            </label>
            <button
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-700 hover:bg-slate-50"
              disabled={!selectedUserId}
              onClick={addShare}
              type="button"
            >
              Add share
            </button>
            {shares.map((share) => {
              const user = sharableUsers.data?.find((item) => item.id === share.userId)
              return (
                <div className="flex items-center justify-between rounded-lg bg-slate-50 px-2 py-2 text-xs" key={share.userId}>
                  <span>{user?.displayName ?? share.userId}</span>
                  <button
                    className="text-red-700"
                    onClick={() => setShares((current) => current.filter((item) => item.userId !== share.userId))}
                    type="button"
                  >
                    Remove
                  </button>
                </div>
              )
            })}
          </div>
        </aside>

        <main className="space-y-4">
          {components.map((component, index) => (
            <div className="rounded-xl border border-slate-200 bg-white p-4" key={component.id ?? index}>
              <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-4">
                <label className="text-xs font-medium text-slate-600">
                  Title
                  <input
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    onChange={(event) => updateComponent(index, { title: event.target.value })}
                    value={component.title}
                  />
                </label>
                <label className="text-xs font-medium text-slate-600">
                  Saved query
                  <select
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    onChange={(event) => updateComponent(index, { savedQueryId: event.target.value })}
                    value={component.savedQueryId}
                  >
                    {savedQueries.data?.map((query) => (
                      <option key={query.id} value={query.id}>{query.name}</option>
                    ))}
                  </select>
                </label>
                <label className="text-xs font-medium text-slate-600">
                  Type
                  <select
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    onChange={(event) => updateComponent(index, { type: event.target.value as DashboardComponentType })}
                    value={component.type}
                  >
                    {componentTypes.map((type) => <option key={type} value={type}>{type}</option>)}
                  </select>
                </label>
                <label className="text-xs font-medium text-slate-600">
                  Width
                  <input
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    min={1}
                    max={12}
                    onChange={(event) => updateComponent(index, { width: Number(event.target.value) })}
                    type="number"
                    value={component.width}
                  />
                </label>
              </div>
              <div className="mt-3 grid gap-3 md:grid-cols-4">
                {(['x', 'y', 'height'] as const).map((field) => (
                  <label className="text-xs font-medium text-slate-600" key={field}>
                    {field.toUpperCase()}
                    <input
                      className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                      min={field === 'height' ? 1 : 0}
                      onChange={(event) => updateComponent(index, { [field]: Number(event.target.value) })}
                      type="number"
                      value={component[field]}
                    />
                  </label>
                ))}
                <label className="text-xs font-medium text-slate-600">
                  X field
                  <input
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    onChange={(event) => updateComponent(index, {
                      configuration: { ...component.configuration, xField: event.target.value },
                    })}
                    value={String(component.configuration.xField ?? '')}
                  />
                </label>
              </div>
              <div className="mt-3 flex justify-end">
                <button
                  className="text-xs font-medium text-red-700"
                  onClick={() => setComponents((current) => current.filter((_, componentIndex) => componentIndex !== index))}
                  type="button"
                >
                  Remove component
                </button>
              </div>
            </div>
          ))}

          {components.length === 0 && (
            <p className="rounded-xl border border-dashed border-slate-300 px-4 py-10 text-center text-sm text-slate-500">
              Add a saved-query component to start building.
            </p>
          )}

          <div className="flex justify-end gap-3">
            <button
              className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              onClick={() => navigate(dashboardId ? `/dashboards/${dashboardId}` : '/dashboards')}
              type="button"
            >
              Cancel
            </button>
            <button
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-50"
              disabled={!name.trim() || createDashboard.isPending || updateDashboard.isPending}
              onClick={() => void handleSave()}
              type="button"
            >
              Save dashboard
            </button>
          </div>
        </main>
      </div>
    </div>
  )
}
