import { useNavigate, useParams } from 'react-router-dom'
import type { ReactNode } from 'react'
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Line,
  LineChart,
  Pie,
  PieChart,
  Scatter,
  ScatterChart,
  Tooltip,
  XAxis,
  YAxis,
  ResponsiveContainer,
} from 'recharts'
import { useDashboard, useComponentData } from '../hooks/useDashboards'
import type { DashboardComponent, ComponentData } from '../types/dashboards'

export default function DashboardDetailPage() {
  const { dashboardId } = useParams()
  const navigate = useNavigate()
  const dashboard = useDashboard(dashboardId)

  if (dashboard.isLoading) return <p className="text-sm text-slate-500">Loading dashboard...</p>
  if (dashboard.isError) {
    return <p className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700" role="alert">{dashboard.error.message}</p>
  }
  if (!dashboard.data) return <p className="text-sm text-slate-500">Dashboard not found.</p>

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">{dashboard.data.name}</h1>
          <p className="mt-1 text-sm text-slate-500">
            {dashboard.data.components.length} visual component{dashboard.data.components.length === 1 ? '' : 's'}
          </p>
        </div>
        {dashboard.data.canEdit && (
          <button
            className="rounded-lg border border-indigo-200 px-4 py-2 text-sm font-medium text-indigo-700 hover:bg-indigo-50"
            onClick={() => navigate(`/dashboards/${dashboard.data.id}/edit`)}
            type="button"
          >
            Edit dashboard
          </button>
        )}
      </header>
      {dashboard.data.components.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white px-4 py-8 text-sm text-slate-500">
          This dashboard has no components.
        </p>
      )}
      <div className="grid gap-4 md:grid-cols-12">
        {dashboard.data.components.map((component) => (
          <DashboardComponentCard
            dashboardId={dashboard.data.id}
            component={component}
            key={component.id}
          />
        ))}
      </div>
    </div>
  )
}

function DashboardComponentCard({
  dashboardId,
  component,
}: {
  dashboardId: string
  component: DashboardComponent
}) {
  const data = useComponentData(dashboardId, component.id)

  return (
    <article
      className="flex min-h-0 flex-col rounded-xl border border-slate-200 bg-white p-4 shadow-sm"
      style={{ gridColumn: `span ${Math.min(component.width, 12)} / span ${Math.min(component.width, 12)}` }}
    >
      <h2 className="text-sm font-semibold text-slate-900">{component.title}</h2>
      {data.isLoading && <p className="mt-6 text-sm text-slate-500">Loading data...</p>}
      {data.isError && (
        <p className="mt-4 text-sm text-red-700" role="alert">{data.error.message}</p>
      )}
      {data.isSuccess && <ComponentVisualization component={component} data={data.data} />}
    </article>
  )
}

function ComponentVisualization({
  component,
  data,
}: {
  component: DashboardComponent
  data: ComponentData
}) {
  const xField = typeof component.configuration.xField === 'string'
    ? component.configuration.xField
    : data.columns.find((column) => typeof data.rows[0]?.[column] === 'string') ?? data.columns[0]
  const yField = typeof component.configuration.yField === 'string'
    ? component.configuration.yField
    : data.columns.find((column) => typeof data.rows[0]?.[column] === 'number') ?? data.columns[1] ?? data.columns[0]

  if (data.rows.length === 0) {
    return <p className="mt-6 text-sm text-slate-500">No rows returned.</p>
  }

  if (component.type === 'Table') {
    return (
      <div className="mt-3 max-h-72 overflow-auto">
        <table className="min-w-full text-left text-xs">
          <thead className="sticky top-0 bg-slate-50 text-slate-500">
            <tr>{data.columns.map((column) => <th className="px-2 py-2" key={column}>{column}</th>)}</tr>
          </thead>
          <tbody>
            {data.rows.map((row, rowIndex) => (
              <tr className="border-t border-slate-100" key={rowIndex}>
                {data.columns.map((column) => <td className="px-2 py-2" key={column}>{String(row[column] ?? '')}</td>)}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    )
  }

  if (component.type === 'Kpi') {
    const value = data.rows[0]?.[yField]
    return (
      <div className="grid min-h-0 flex-1 place-items-center">
        <div className="text-center">
          <div className="text-4xl font-semibold text-slate-900">{String(value ?? '—')}</div>
          <div className="mt-1 text-xs text-slate-500">{yField}</div>
        </div>
      </div>
    )
  }

  const chartData = data.rows.map((row) => ({ ...row, [xField]: row[xField], [yField]: row[yField] }))
  const pieName = xField

  if (component.type === 'Pie') {
    return (
      <div className="mt-3 min-h-0 flex-1">
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Pie data={chartData} dataKey={yField} nameKey={pieName} fill="#4f46e5" label />
            <Tooltip />
          </PieChart>
        </ResponsiveContainer>
      </div>
    )
  }

  if (component.type === 'Line') {
    return <ChartFrame><LineChart data={chartData}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey={xField} /><YAxis /><Tooltip /><Line type="monotone" dataKey={yField} stroke="#4f46e5" /></LineChart></ChartFrame>
  }
  if (component.type === 'Area') {
    return <ChartFrame><AreaChart data={chartData}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey={xField} /><YAxis /><Tooltip /><Area type="monotone" dataKey={yField} stroke="#4f46e5" fill="#c7d2fe" /></AreaChart></ChartFrame>
  }
  if (component.type === 'Scatter') {
    return <ChartFrame><ScatterChart><CartesianGrid /><XAxis dataKey={xField} name={xField} /><YAxis dataKey={yField} name={yField} /><Tooltip /><Scatter data={chartData} fill="#4f46e5" /></ScatterChart></ChartFrame>
  }
  return <ChartFrame><BarChart data={chartData}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey={xField} /><YAxis /><Tooltip /><Bar dataKey={yField} fill="#4f46e5" /></BarChart></ChartFrame>
}

function ChartFrame({ children }: { children: ReactNode }) {
  return <div className="mt-3 min-h-0 flex-1"><ResponsiveContainer width="100%" height="100%">{children}</ResponsiveContainer></div>
}
