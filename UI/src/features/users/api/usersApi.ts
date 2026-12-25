import type { ApplicationUser, UserFormValues } from '../types/user'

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
  return parseResponse<ApplicationUser[]>(await fetch(usersUrl))
}

export async function createUser(values: UserFormValues): Promise<ApplicationUser> {
  return parseResponse<ApplicationUser>(
    await fetch(usersUrl, {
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
    await fetch(`${usersUrl}/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(values),
    }),
  )
}

export async function deleteUser(id: string): Promise<void> {
  await parseResponse<void>(
    await fetch(`${usersUrl}/${id}`, { method: 'DELETE' }),
  )
}
