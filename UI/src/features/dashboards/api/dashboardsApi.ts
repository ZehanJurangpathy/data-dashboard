import { authenticatedFetch } from '../../authentication/api/authApi'
import type { ApplicationUser } from '../../users/types/user'
import type {
  ComponentData,
  Dashboard,
  SaveDashboardRequest,
} from '../types/dashboards'

const baseUrl = '/api/dashboards'

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null) as
      | { detail?: string; message?: string; errors?: Record<string, string[]> }
      | null
    throw new Error(
      body?.detail
      ?? body?.message
      ?? (body?.errors ? Object.values(body.errors).flat()[0] : undefined)
      ?? 'The request could not be completed.',
    )
  }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export async function getDashboards(): Promise<Dashboard[]> {
  return parseResponse(await authenticatedFetch(`${baseUrl}/`))
}

export async function getDashboard(id: string): Promise<Dashboard> {
  return parseResponse(await authenticatedFetch(`${baseUrl}/${id}`))
}

export async function getSharableUsers(): Promise<ApplicationUser[]> {
  return parseResponse(await authenticatedFetch(`${baseUrl}/users`))
}

export async function createDashboard(request: SaveDashboardRequest): Promise<Dashboard> {
  return parseResponse(await authenticatedFetch(`${baseUrl}/`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  }))
}

export async function updateDashboard(
  id: string,
  request: SaveDashboardRequest,
): Promise<Dashboard> {
  return parseResponse(await authenticatedFetch(`${baseUrl}/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  }))
}

export async function deleteDashboard(id: string): Promise<void> {
  await parseResponse(await authenticatedFetch(`${baseUrl}/${id}`, { method: 'DELETE' }))
}

export async function getComponentData(
  dashboardId: string,
  componentId: string,
): Promise<ComponentData> {
  return parseResponse(await authenticatedFetch(
    `${baseUrl}/${dashboardId}/components/${componentId}/data`,
    { method: 'POST' },
  ))
}
