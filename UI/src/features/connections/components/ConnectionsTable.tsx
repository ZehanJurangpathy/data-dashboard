import type { SqlServerConnection } from '../types/connection'

type ConnectionsTableProps = {
  connections: SqlServerConnection[]
  onEdit: (connection: SqlServerConnection) => void
  onSetActive: (connection: SqlServerConnection) => void
}

export default function ConnectionsTable({
  connections,
  onEdit,
  onSetActive,
}: ConnectionsTableProps) {
  if (connections.length === 0) {
    return <p className="px-4 py-8 text-sm text-slate-500">No SQL Server connections have been configured.</p>
  }

  return (
    <div className="overflow-x-auto">
      <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
        <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
          <tr>
            <th className="px-4 py-3 font-semibold">Connection</th>
            <th className="px-4 py-3 font-semibold">Server / database</th>
            <th className="px-4 py-3 font-semibold">Authentication</th>
            <th className="px-4 py-3 font-semibold">Status</th>
            <th className="px-4 py-3 text-right font-semibold">Actions</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-200 bg-white">
          {connections.map((connection) => (
            <tr key={connection.id}>
              <td className="px-4 py-3 font-medium text-slate-900">{connection.name}</td>
              <td className="px-4 py-3 text-slate-700">
                <div>{connection.server}</div>
                <div className="text-xs text-slate-500">{connection.database}</div>
              </td>
              <td className="px-4 py-3 text-slate-700">
                {connection.authenticationType === 'SqlPassword'
                  ? `SQL login (${connection.userName})`
                  : 'Windows integrated'}
              </td>
              <td className="px-4 py-3">
                <span className={`rounded-full px-2 py-1 text-xs font-medium ${
                  connection.isActive
                    ? 'bg-emerald-50 text-emerald-700'
                    : 'bg-slate-100 text-slate-600'
                }`}>
                  {connection.isActive ? 'Active' : 'Archived'}
                </span>
              </td>
              <td className="px-4 py-3">
                <div className="flex justify-end gap-2">
                  <button
                    className="rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                    onClick={() => onEdit(connection)}
                    type="button"
                  >
                    Edit
                  </button>
                  <button
                    className="rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                    onClick={() => onSetActive(connection)}
                    type="button"
                  >
                    {connection.isActive ? 'Archive' : 'Enable'}
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
