import { authenticatedFetch } from '../../authentication/api/authApi'
import type {
  ConnectionTestResult,
  SqlServerConnection,
  SqlServerConnectionValues,
} from '../types/connection'

const connectionsUrl = '/api/connections'

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null) as
      | { title?: string; detail?: string; errors?: Record<string, string[]> }
      | null
    const detail = body?.detail
      ?? (body?.errors ? Object.values(body.errors).flat()[0] : undefined)
      ?? 'The request could not be completed.'
    throw new Error(detail)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return response.json() as Promise<T>
}

export async function getConnections(): Promise<SqlServerConnection[]> {
  return parseResponse<SqlServerConnection[]>(await authenticatedFetch(connectionsUrl))
}

export async function createConnection(
  values: SqlServerConnectionValues,
): Promise<SqlServerConnection> {
  return parseResponse<SqlServerConnection>(
    await authenticatedFetch(connectionsUrl, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}

export async function updateConnection(
  id: string,
  values: SqlServerConnectionValues,
): Promise<SqlServerConnection> {
  return parseResponse<SqlServerConnection>(
    await authenticatedFetch(`${connectionsUrl}/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}

export async function setConnectionActive(
  id: string,
  isActive: boolean,
): Promise<void> {
  await parseResponse<void>(
    await authenticatedFetch(`${connectionsUrl}/${id}/status`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ isActive }),
    }),
  )
}

export async function testConnection(
  values: SqlServerConnectionValues,
): Promise<ConnectionTestResult> {
  return parseResponse<ConnectionTestResult>(
    await authenticatedFetch(`${connectionsUrl}/test`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}
