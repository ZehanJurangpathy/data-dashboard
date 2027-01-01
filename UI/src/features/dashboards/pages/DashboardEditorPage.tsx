import { useEffect, useRef, useState, type PointerEvent as ReactPointerEvent } from 'react'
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

const GRID_COLUMNS = 12
const GRID_ROW_HEIGHT = 112
const GRID_GAP = 16
const MAX_GRID_HEIGHT = 100

type Interaction =
  | {
      index: number
      mode: 'drag'
      startClientX: number
      startClientY: number
      layout: Pick<DashboardComponentRequest, 'x' | 'y' | 'width' | 'height'>
    }
  | {
      index: number
      mode: 'resize'
      startClientX: number
      startClientY: number
      layout: Pick<DashboardComponentRequest, 'x' | 'y' | 'width' | 'height'>
    }

export default function DashboardEditorPage() {
  const { dashboardId } = useParams()
  const navigate = useNavigate()
  const existing = useDashboard(dashboardId)
  const savedQueries = useSavedQueries()
  const sharableUsers = useSharableUsers()
  const createDashboard = useCreateDashboard()
  const updateDashboard = useUpdateDashboard()

  const gridRef = useRef<HTMLDivElement>(null)
  const interactionRef = useRef<Interaction | null>(null)
  const [name, setName] = useState('')
  const [components, setComponents] = useState<DashboardComponentRequest[]>([])
  const [shares, setShares] = useState<DashboardShareRequest[]>([])
  const [selectedIndex, setSelectedIndex] = useState<number | null>(null)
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
    const position = findAvailablePosition(components, 6, 3)
    setComponents((current) => [
      ...current,
      {
        savedQueryId: savedQueries.data![0].id,
        type: 'Table',
        title: 'New component',
        x: position.x,
        y: position.y,
        width: 6,
        height: 3,
        configuration: {},
      },
    ])
    setSelectedIndex(components.length)
  }

  function updateComponent(index: number, patch: Partial<DashboardComponentRequest>) {
    setComponents((current) => current.map((component, componentIndex) =>
      componentIndex === index ? { ...component, ...patch } : component))
  }

  function updateComponentSafely(index: number, patch: Partial<DashboardComponentRequest>) {
    setComponents((current) => {
      const candidate = { ...current[index], ...patch }
      candidate.x = clamp(candidate.x, 0, GRID_COLUMNS - 1)
      candidate.y = clamp(candidate.y, 0, MAX_GRID_HEIGHT - 1)
      candidate.width = clamp(candidate.width, 1, GRID_COLUMNS)
      candidate.height = clamp(candidate.height, 1, MAX_GRID_HEIGHT)

      if (candidate.x + candidate.width > GRID_COLUMNS) {
        candidate.x = GRID_COLUMNS - candidate.width
      }

      if (current.some((component, componentIndex) =>
        componentIndex !== index && overlaps(candidate, component))) {
        return current
      }

      return current.map((component, componentIndex) =>
        componentIndex === index ? candidate : component)
    })
  }

  function beginInteraction(
    event: ReactPointerEvent<HTMLElement>,
    index: number,
    mode: 'drag' | 'resize',
  ) {
    event.preventDefault()
    event.stopPropagation()
    gridRef.current?.setPointerCapture(event.pointerId)
    setSelectedIndex(index)
    const component = components[index]
    interactionRef.current = {
      index,
      mode,
      startClientX: event.clientX,
      startClientY: event.clientY,
      layout: {
        x: component.x,
        y: component.y,
        width: component.width,
        height: component.height,
      },
    }
  }

  function moveInteraction(event: ReactPointerEvent<HTMLElement>) {
    const interaction = interactionRef.current
    const grid = gridRef.current
    if (!interaction || !grid) return

    const rect = grid.getBoundingClientRect()
    const columnUnit = (rect.width - (GRID_COLUMNS - 1) * GRID_GAP) / GRID_COLUMNS
    const columnStep = columnUnit + GRID_GAP
    const rowStep = GRID_ROW_HEIGHT + GRID_GAP

    if (interaction.mode === 'drag') {
      const x = clamp(
        interaction.layout.x + Math.round((event.clientX - interaction.startClientX) / columnStep),
        0,
        GRID_COLUMNS - interaction.layout.width,
      )
      const y = clamp(
        interaction.layout.y + Math.round((event.clientY - interaction.startClientY) / rowStep),
        0,
        MAX_GRID_HEIGHT - interaction.layout.height,
      )
      updateComponent(interaction.index, { x, y })
    } else {
      const width = clamp(
        interaction.layout.width + Math.round((event.clientX - interaction.startClientX) / columnStep),
        1,
        GRID_COLUMNS - interaction.layout.x,
      )
      const height = clamp(
        interaction.layout.height + Math.round((event.clientY - interaction.startClientY) / rowStep),
        1,
        MAX_GRID_HEIGHT - interaction.layout.y,
      )
      updateComponentSafely(interaction.index, { width, height })
    }
  }

  function endInteraction(event: ReactPointerEvent<HTMLElement>) {
    const interaction = interactionRef.current
    if (!interaction) return

    interactionRef.current = null
    if (gridRef.current?.hasPointerCapture(event.pointerId)) {
      gridRef.current.releasePointerCapture(event.pointerId)
    }

    if (interaction.mode === 'drag') {
      setComponents((current) => {
        const moved = current[interaction.index]
        if (!moved) return current

        const collidingIndices = current
          .map((component, index) => ({ component, index }))
          .filter(({ component, index }) =>
            index !== interaction.index && overlaps(moved, component))

        if (collidingIndices.length === 0) return current

        if (collidingIndices.length === 1) {
          const { component: target, index: targetIndex } = collidingIndices[0]
          const sameSize =
            moved.width === target.width &&
            moved.height === target.height

          if (sameSize) {
            return current.map((component, index) => {
              if (index === interaction.index) {
                return { ...component, x: target.x, y: target.y }
              }
              if (index === targetIndex) {
                return {
                  ...component,
                  x: interaction.layout.x,
                  y: interaction.layout.y,
                }
              }
              return component
            })
          }
        }

        return current.map((component, index) =>
          index === interaction.index
            ? { ...component, ...interaction.layout }
            : component)
      })
    }
  }

  function addShare() {
    if (!selectedUserId) return
    setShares((current) => [
      ...current.filter((share) => share.userId !== selectedUserId),
      { userId: selectedUserId, canEdit: selectedCanEdit },
    ])
  }

  const gridRows = Math.max(
    4,
    ...components.map((component) => component.y + component.height),
  )
  const selectedComponent = selectedIndex === null ? null : components[selectedIndex]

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

          {selectedComponent && selectedIndex !== null && (
            <div className="space-y-3 border-t border-slate-200 pt-4">
              <h2 className="text-sm font-semibold text-slate-900">Selected component</h2>
              <label className="block text-xs font-medium text-slate-600">
                Title
                <input
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  onChange={(event) => updateComponent(selectedIndex, { title: event.target.value })}
                  value={selectedComponent.title}
                />
              </label>
              <label className="block text-xs font-medium text-slate-600">
                Saved query
                <select
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  onChange={(event) => updateComponent(selectedIndex, { savedQueryId: event.target.value })}
                  value={selectedComponent.savedQueryId}
                >
                  {savedQueries.data?.map((query) => (
                    <option key={query.id} value={query.id}>{query.name}</option>
                  ))}
                </select>
              </label>
              <label className="block text-xs font-medium text-slate-600">
                Type
                <select
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  onChange={(event) => updateComponent(selectedIndex, { type: event.target.value as DashboardComponentType })}
                  value={selectedComponent.type}
                >
                  {componentTypes.map((type) => <option key={type} value={type}>{type}</option>)}
                </select>
              </label>
              <label className="block text-xs font-medium text-slate-600">
                X field
                <input
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  onChange={(event) => updateComponent(selectedIndex, {
                    configuration: { ...selectedComponent.configuration, xField: event.target.value },
                  })}
                  value={String(selectedComponent.configuration.xField ?? '')}
                />
              </label>
              <div className="grid grid-cols-2 gap-2">
                {(['x', 'y', 'width', 'height'] as const).map((field) => (
                  <label className="text-xs font-medium text-slate-600" key={field}>
                    {field.toUpperCase()}
                    <input
                      className="mt-1 w-full rounded-lg border border-slate-300 px-2 py-2 text-sm"
                      min={field === 'x' || field === 'y' ? 0 : 1}
                      max={field === 'width' ? 12 : undefined}
                      onChange={(event) => updateComponentSafely(selectedIndex, { [field]: Number(event.target.value) })}
                      type="number"
                      value={selectedComponent[field]}
                    />
                  </label>
                ))}
              </div>
              <button
                className="text-xs font-medium text-red-700"
                onClick={() => {
                  setComponents((current) => current.filter((_, index) => index !== selectedIndex))
                  setSelectedIndex(null)
                }}
                type="button"
              >
                Remove component
              </button>
            </div>
          )}

          <div className="space-y-2 border-t border-slate-200 pt-4">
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

        <main className="min-w-0 space-y-4">
          <div
            aria-label="Dashboard component grid"
            className="relative grid overflow-hidden rounded-xl border border-slate-300 bg-slate-100 p-4"
            onPointerCancel={endInteraction}
            onPointerMove={moveInteraction}
            onPointerUp={endInteraction}
            ref={gridRef}
            style={{
              gridTemplateColumns: `repeat(${GRID_COLUMNS}, minmax(0, 1fr))`,
              gridTemplateRows: `repeat(${gridRows}, ${GRID_ROW_HEIGHT}px)`,
              gap: GRID_GAP,
            }}
          >
            {components.length === 0 && (
              <p className="absolute inset-0 grid place-items-center px-4 text-center text-sm text-slate-500">
                Add a component to start building your dashboard.
              </p>
            )}
            {components.map((component, index) => (
              <article
                className={[
                  'relative min-w-0 rounded-xl border bg-white p-3 shadow-sm',
                  selectedIndex === index
                    ? 'border-indigo-500 ring-2 ring-indigo-200'
                    : 'border-slate-300',
                ].join(' ')}
                key={component.id ?? index}
                onClick={() => setSelectedIndex(index)}
                style={getGridCardStyle(component)}
              >
                <button
                  aria-label={`Drag ${component.title}`}
                  className="flex w-full cursor-grab touch-none items-center gap-2 border-b border-slate-100 pb-2 text-left active:cursor-grabbing"
                  onPointerDown={(event) => beginInteraction(event, index, 'drag')}
                  type="button"
                >
                  <span aria-hidden="true" className="grid grid-cols-2 gap-0.5">
                    {[0, 1, 2, 3, 4, 5].map((dot) => (
                      <span className="size-1 rounded-full bg-slate-400" key={dot} />
                    ))}
                  </span>
                  <span className="truncate text-sm font-semibold text-slate-900">{component.title}</span>
                  <span className="ml-auto text-[10px] uppercase tracking-wide text-slate-400">{component.type}</span>
                </button>
                <div className="mt-3 grid h-[calc(100%-44px)] place-items-center rounded-lg bg-slate-50 text-xs text-slate-400">
                  {component.width} × {component.height} grid
                </div>
                <button
                  aria-label={`Resize ${component.title}`}
                  className="absolute bottom-1 right-1 size-5 cursor-se-resize touch-none rounded-br-lg"
                  onPointerDown={(event) => beginInteraction(event, index, 'resize')}
                  type="button"
                >
                  <span aria-hidden="true" className="absolute bottom-1 right-1 block size-2 border-b-2 border-r-2 border-indigo-500" />
                </button>
              </article>
            ))}
          </div>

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

function clamp(value: number, minimum: number, maximum: number) {
  return Math.min(Math.max(value, minimum), maximum)
}

function overlaps(
  first: Pick<DashboardComponentRequest, 'x' | 'y' | 'width' | 'height'>,
  second: Pick<DashboardComponentRequest, 'x' | 'y' | 'width' | 'height'>,
) {
  return first.x < second.x + second.width &&
    first.x + first.width > second.x &&
    first.y < second.y + second.height &&
    first.y + first.height > second.y
}

function findAvailablePosition(
  components: DashboardComponentRequest[],
  width: number,
  height: number,
) {
  for (let y = 0; y < MAX_GRID_HEIGHT; y += 1) {
    for (let x = 0; x <= GRID_COLUMNS - width; x += 1) {
      const candidate = { x, y, width, height }
      if (!components.some((component) => overlaps(candidate, component))) {
        return candidate
      }
    }
  }
  return { x: 0, y: components.length, width, height }
}

function getGridCardStyle(component: DashboardComponentRequest) {
  return {
    gridColumn: `${component.x + 1} / span ${component.width}`,
    gridRow: `${component.y + 1} / span ${component.height}`,
  }
}
