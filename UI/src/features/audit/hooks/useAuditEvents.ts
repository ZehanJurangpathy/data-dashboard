import { useQuery } from '@tanstack/react-query'
import { getAuditEvents } from '../api/auditApi'

export function useAuditEvents(action: string, outcome: string, page: number) {
  return useQuery({
    queryKey: ['audit-events', action, outcome, page],
    queryFn: () => getAuditEvents(action, outcome, page),
  })
}
