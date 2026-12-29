import { useState } from 'react'
import { useAuditEvents } from '../hooks/useAuditEvents'

export default function AuditPage() {
  const [action, setAction] = useState('')
  const [outcome, setOutcome] = useState('')
  const [page, setPage] = useState(1)
  const auditQuery = useAuditEvents(action, outcome, page)
  const pageCount = auditQuery.data
    ? Math.max(1, Math.ceil(auditQuery.data.totalCount / auditQuery.data.pageSize))
    : 1

  return (
    <div className="space-y-6">
      <header>
        <h1 className="text-2xl font-semibold text-slate-950">Audit log</h1>
        <p className="mt-1 text-sm text-slate-600">
          Review security, user-administration, and connection activity.
        </p>
      </header>

      <section className="flex flex-wrap gap-3 rounded-xl border border-slate-200 bg-white p-4">
        <label className="space-y-1 text-sm font-medium text-slate-700">
          Action
          <input
            className="block rounded-lg border border-slate-300 px-3 py-2 font-normal"
            onChange={(event) => {
              setAction(event.target.value)
              setPage(1)
            }}
            placeholder="Filter action"
            value={action}
          />
        </label>
        <label className="space-y-1 text-sm font-medium text-slate-700">
          Outcome
          <select
            className="block rounded-lg border border-slate-300 bg-white px-3 py-2 font-normal"
            onChange={(event) => {
              setOutcome(event.target.value)
              setPage(1)
            }}
            value={outcome}
          >
            <option value="">All outcomes</option>
            <option value="Succeeded">Succeeded</option>
            <option value="Failed">Failed</option>
            <option value="Accepted">Accepted</option>
          </select>
        </label>
      </section>

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        {auditQuery.isLoading && (
          <div className="px-4 py-8 text-sm text-slate-500">Loading audit events...</div>
        )}
        {auditQuery.isError && (
          <div className="px-4 py-8 text-sm text-red-700">
            {(auditQuery.error as Error).message}
          </div>
        )}
        {auditQuery.isSuccess && auditQuery.data.items.length === 0 && (
          <div className="px-4 py-8 text-sm text-slate-500">No matching audit events.</div>
        )}
        {auditQuery.isSuccess && auditQuery.data.items.length > 0 && (
          <>
            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3 font-semibold">Time (UTC)</th>
                    <th className="px-4 py-3 font-semibold">Actor</th>
                    <th className="px-4 py-3 font-semibold">Action</th>
                    <th className="px-4 py-3 font-semibold">Target</th>
                    <th className="px-4 py-3 font-semibold">Outcome</th>
                    <th className="px-4 py-3 font-semibold">Details</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200">
                  {auditQuery.data.items.map((event) => (
                    <tr key={event.id}>
                      <td className="whitespace-nowrap px-4 py-3 text-slate-600">
                        {new Date(event.occurredAtUtc).toLocaleString(undefined, {
                          timeZone: 'UTC',
                        })}
                      </td>
                      <td className="px-4 py-3 text-slate-700">
                        {event.actor ?? 'Anonymous'}
                      </td>
                      <td className="px-4 py-3 font-medium text-slate-900">{event.action}</td>
                      <td className="px-4 py-3 text-slate-700">
                        {[event.targetType, event.targetId].filter(Boolean).join(': ') || '—'}
                      </td>
                      <td className="px-4 py-3 text-slate-700">{event.outcome}</td>
                      <td className="max-w-64 break-words px-4 py-3 text-xs text-slate-500">
                        {event.metadataJson ?? '—'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <footer className="flex items-center justify-between border-t border-slate-200 px-4 py-3 text-sm text-slate-600">
              <span>
                {auditQuery.data.totalCount} events · Page {page} of {pageCount}
              </span>
              <div className="flex gap-2">
                <button
                  className="rounded-md border border-slate-300 px-3 py-1.5 disabled:opacity-50"
                  disabled={page <= 1}
                  onClick={() => setPage((current) => current - 1)}
                  type="button"
                >
                  Previous
                </button>
                <button
                  className="rounded-md border border-slate-300 px-3 py-1.5 disabled:opacity-50"
                  disabled={page >= pageCount}
                  onClick={() => setPage((current) => current + 1)}
                  type="button"
                >
                  Next
                </button>
              </div>
            </footer>
          </>
        )}
      </section>
    </div>
  )
}
