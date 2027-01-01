import { authenticatedFetch } from '../../authentication/api/authApi'
import type {
  ConnectionOption,
  QueryPreview,
  SavedQuery,
  SchemaTable,
  VisualQueryDefinition,
} from '../types/queryBuilder'

const baseUrl = '/api/query-builder'

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null) as
      | { title?: string; detail?: string; message?: string; errors?: Record<string, string[]> }
      | null
    const detail = body?.detail
      ?? body?.message
      ?? (body?.errors ? Object.values(body.errors).flat()[0] : undefined)
      ?? 'The request could not be completed.'
    throw new Error(detail)
  }
  if (response.status === 204) {
    return undefined as T
  }
  return response.json() as Promise<T>
}

export async function getAvailableConnections(): Promise<ConnectionOption[]> {
  return parseResponse<ConnectionOption[]>(await authenticatedFetch('/api/connections/available'))
}

export async function getQuerySchema(connectionId: string): Promise<SchemaTable[]> {
  return parseResponse<SchemaTable[]>(
    await authenticatedFetch(`${baseUrl}/connections/${connectionId}/schema`),
  )
}

export async function previewQuery(definition: VisualQueryDefinition): Promise<QueryPreview> {
  return parseResponse<QueryPreview>(await authenticatedFetch(`${baseUrl}/preview`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(definition),
  }))
}

export async function getSavedQueries(connectionId?: string): Promise<SavedQuery[]> {
  const url = connectionId
    ? `${baseUrl}/queries?connectionId=${encodeURIComponent(connectionId)}`
    : `${baseUrl}/queries`
  return parseResponse<SavedQuery[]>(await authenticatedFetch(url))
}

export async function getSavedQuery(id: string): Promise<SavedQuery> {
  return parseResponse<SavedQuery>(await authenticatedFetch(`${baseUrl}/queries/${id}`))
}

export async function saveQuery(name: string, definition: VisualQueryDefinition): Promise<SavedQuery> {
  return parseResponse<SavedQuery>(await authenticatedFetch(`${baseUrl}/queries`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, definition }),
  }))
}

export async function updateQuery(
  id: string,
  name: string,
  definition: VisualQueryDefinition,
): Promise<SavedQuery> {
  return parseResponse<SavedQuery>(await authenticatedFetch(`${baseUrl}/queries/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, definition }),
  }))
}

export async function deleteQuery(id: string): Promise<void> {
  await parseResponse<void>(await authenticatedFetch(`${baseUrl}/queries/${id}`, {
    method: 'DELETE',
  }))
}
