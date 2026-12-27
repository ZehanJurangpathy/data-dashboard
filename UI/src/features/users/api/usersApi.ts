import type { ApplicationUser, UserFormValues } from '../types/user'
import { authenticatedFetch } from '../../authentication/api/authApi'

export type CreatedUserResult = {
  user: ApplicationUser
  temporaryPassword: string
}

const usersUrl = '/api/users'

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

export async function getUsers(): Promise<ApplicationUser[]> {
  return parseResponse<ApplicationUser[]>(await authenticatedFetch(usersUrl))
}

export async function createUser(values: UserFormValues): Promise<CreatedUserResult> {
  return parseResponse<CreatedUserResult>(
    await authenticatedFetch(usersUrl, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}

export async function updateUser(
  id: string,
  values: UserFormValues,
): Promise<ApplicationUser> {
  return parseResponse<ApplicationUser>(
    await authenticatedFetch(`${usersUrl}/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}

export async function deleteUser(id: string): Promise<void> {
  await parseResponse<void>(
    await authenticatedFetch(`${usersUrl}/${id}`, { method: 'DELETE' }),
  )
}
