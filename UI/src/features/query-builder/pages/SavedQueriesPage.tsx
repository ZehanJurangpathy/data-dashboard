import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useDeleteQuery, useSavedQueries } from '../hooks/useQueryBuilder'

type QueryToDelete = {
  id: string
  name: string
}

export default function SavedQueriesPage() {
  const navigate = useNavigate()
  const savedQueries = useSavedQueries()
  const deleteQuery = useDeleteQuery()
  const deleteDialog = useRef<HTMLDialogElement>(null)
  const [queryToDelete, setQueryToDelete] = useState<QueryToDelete | null>(null)
  const [actionError, setActionError] = useState('')

  useEffect(() => {
    const dialog = deleteDialog.current
    if (!dialog) return

    if (queryToDelete && !dialog.open) {
      dialog.showModal()
    } else if (!queryToDelete && dialog.open) {
      dialog.close()
    }
  }, [queryToDelete])

  async function confirmDelete() {
    if (!queryToDelete) return
    setActionError('')
    try {
      await deleteQuery.mutateAsync(queryToDelete.id)
      setQueryToDelete(null)
    } catch (error) {
      setActionError((error as Error).message)
    }
  }

  function closeDeleteDialog() {
    if (deleteQuery.isPending) return
    setActionError('')
    setQueryToDelete(null)
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Saved queries</h1>
          <p className="mt-1 text-sm text-slate-500">
            Create and manage reusable visual queries.
          </p>
        </div>
        <button
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
          onClick={() => navigate('/query-builder/create')}
          type="button"
        >
          Create query
        </button>
      </header>

      {savedQueries.isLoading && (
        <p className="rounded-xl border border-slate-200 bg-white px-4 py-8 text-sm text-slate-500">
          Loading saved queries...
        </p>
      )}
      {savedQueries.isError && (
        <p className="rounded-xl border border-red-200 bg-red-50 px-4 py-8 text-sm text-red-700" role="alert">
          {savedQueries.error.message}
        </p>
      )}
      {savedQueries.isSuccess && savedQueries.data.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white px-4 py-8 text-sm text-slate-500">
          No saved queries yet. Create a query to get started.
        </p>
      )}
      {savedQueries.isSuccess && savedQueries.data.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
          <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
            <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3 font-semibold" scope="col">Query</th>
                <th className="px-4 py-3 font-semibold" scope="col">Last updated</th>
                <th className="px-4 py-3 text-right font-semibold" scope="col">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 bg-white">
              {savedQueries.data.map((query) => (
                <tr key={query.id}>
                  <td className="px-4 py-3 font-medium text-slate-900">{query.name}</td>
                  <td className="whitespace-nowrap px-4 py-3 text-slate-600">
                    {new Date(query.updatedAtUtc).toLocaleString()}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-2">
                      <button
                        className="rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                        onClick={() => navigate(`/query-builder/${query.id}/edit`)}
                        type="button"
                      >
                        Edit
                      </button>
                      <button
                        className="rounded-md border border-red-200 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50 disabled:cursor-not-allowed disabled:opacity-50"
                        disabled={deleteQuery.isPending}
                        onClick={() => {
                          setActionError('')
                          setQueryToDelete({ id: query.id, name: query.name })
                        }}
                        type="button"
                      >
                        Delete
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog
        aria-describedby="delete-query-description"
        aria-labelledby="delete-query-title"
        className="m-auto w-[calc(100%-2rem)] max-w-md rounded-xl p-0 text-left shadow-xl backdrop:bg-slate-950/40"
        onCancel={(event) => {
          event.preventDefault()
          closeDeleteDialog()
        }}
        ref={deleteDialog}
      >
        {queryToDelete && (
          <div className="p-6">
            <h2 className="text-lg font-semibold text-slate-900" id="delete-query-title">
              Delete query?
            </h2>
            <p className="mt-2 text-sm text-slate-600" id="delete-query-description">
              Delete “{queryToDelete.name}”? This action cannot be undone.
            </p>
            {actionError && <p className="mt-3 text-sm text-red-700" role="alert">{actionError}</p>}
            <div className="mt-6 flex justify-end gap-3">
              <button
                className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                disabled={deleteQuery.isPending}
                onClick={closeDeleteDialog}
                type="button"
              >
                Cancel
              </button>
              <button
                className="rounded-lg bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700 disabled:cursor-not-allowed disabled:opacity-50"
                disabled={deleteQuery.isPending}
                onClick={() => void confirmDelete()}
                type="button"
              >
                {deleteQuery.isPending ? 'Deleting...' : 'Delete query'}
              </button>
            </div>
          </div>
        )}
      </dialog>
    </div>
  )
}
