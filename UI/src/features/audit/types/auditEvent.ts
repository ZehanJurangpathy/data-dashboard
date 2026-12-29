export type AuditEvent = {
  id: string
  actorId: string | null
  actor: string | null
  action: string
  targetType: string | null
  targetId: string | null
  occurredAtUtc: string
  outcome: string
  metadataJson: string | null
  sourceIpAddress: string | null
  correlationId: string | null
}

export type AuditEventPage = {
  items: AuditEvent[]
  page: number
  pageSize: number
  totalCount: number
}

export type AuditEventFilters = {
  action: string
  outcome: string
  page: number
}
