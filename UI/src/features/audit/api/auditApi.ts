import { authenticatedFetch } from '../../authentication/api/authApi'
import type { AuditEventPage } from '../types/auditEvent'

async function getAuditEvents(
  action: string,
  outcome: string,
  page: number,
): Promise<AuditEventPage> {
  const query = new URLSearchParams({ page: String(page), pageSize: '50' })
  if (action) {
    query.set('action', action)
  }
  if (outcome) {
    query.set('outcome', outcome)
  }

  const response = await authenticatedFetch(`/api/audit?${query.toString()}`)
  if (!response.ok) {
    const body = await response.json().catch(() => null) as
      | { title?: string; detail?: string; errors?: Record<string, string[]> }
      | null
    const detail = body?.detail
      ?? (body?.errors ? Object.values(body.errors).flat()[0] : undefined)
      ?? 'The request could not be completed.'
    throw new Error(detail)
  }

  return response.json() as Promise<AuditEventPage>
}

export { getAuditEvents }
