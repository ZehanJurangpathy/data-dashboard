import { useState } from 'react'
import ConnectionForm from '../components/ConnectionForm'
import ConnectionsTable from '../components/ConnectionsTable'
import {
  useConnections,
  useCreateConnection,
  useSetConnectionActive,
  useTestConnection,
  useUpdateConnection,
} from '../hooks/useConnections'
import type {
  SqlServerConnection,
  SqlServerConnectionValues,
} from '../types/connection'

export default function ConnectionsPage() {
  const connectionsQuery = useConnections()
  const createConnection = useCreateConnection()
  const updateConnection = useUpdateConnection()
  const setConnectionActive = useSetConnectionActive()
  const testConnection = useTestConnection()
  const [editingConnection, setEditingConnection] = useState<SqlServerConnection>()
  const [showForm, setShowForm] = useState(false)
  const [actionError, setActionError] = useState('')

  async function save(values: SqlServerConnectionValues) {
    if (editingConnection) {
      await updateConnection.mutateAsync({ id: editingConnection.id, values })
    } else {
      await createConnection.mutateAsync(values)
    }

    setEditingConnection(undefined)
    setShowForm(false)
  }

  async function toggleActive(connection: SqlServerConnection) {
    const nextIsActive = !connection.isActive
    const action = nextIsActive ? 'Enable' : 'Archive'
    if (!window.confirm(`${action} ${connection.name}?`)) {
      return
    }

    setActionError('')
    try {
      await setConnectionActive.mutateAsync({
        id: connection.id,
        isActive: nextIsActive,
      })
    } catch (error) {
      setActionError((error as Error).message)
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-950">SQL Server connections</h1>
          <p className="mt-1 text-sm text-slate-600">
            Manage encrypted, read-only data sources for future query workflows.
          </p>
        </div>
        <button
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
          onClick={() => {
            setActionError('')
            setEditingConnection(undefined)
            setShowForm(true)
          }}
          type="button"
        >
          Add connection
        </button>
      </div>

      {showForm && (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="mb-4 text-lg font-semibold text-slate-900">
            {editingConnection ? 'Edit connection' : 'Add connection'}
          </h2>
          <ConnectionForm
            initialConnection={editingConnection}
            onCancel={() => {
              setEditingConnection(undefined)
              setShowForm(false)
            }}
            onSubmit={save}
            onTest={async (values) => {
              await testConnection.mutateAsync(values)
            }}
          />
        </section>
      )}

      {actionError && <p className="text-sm text-red-700" role="alert">{actionError}</p>}
      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        {connectionsQuery.isLoading && (
          <div className="px-4 py-8 text-sm text-slate-500">Loading connections...</div>
        )}
        {connectionsQuery.isError && (
          <div className="px-4 py-8 text-sm text-red-700">
            {(connectionsQuery.error as Error).message}
          </div>
        )}
        {connectionsQuery.isSuccess && (
          <ConnectionsTable
            connections={connectionsQuery.data}
            onEdit={(connection) => {
              setActionError('')
              setEditingConnection(connection)
              setShowForm(true)
            }}
            onSetActive={(connection) => void toggleActive(connection)}
          />
        )}
      </section>
    </div>
  )
}
