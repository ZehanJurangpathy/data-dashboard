import type {
  AuthenticationResponse,
  AuthenticatedUser,
  LoginValues,
  PasswordResetValues,
} from '../types/auth'

let accessToken: string | null = null
let refreshInProgress: Promise<AuthenticationResponse | null> | null = null

function setAccessToken(token: string | null) {
  accessToken = token
}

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

  if (response.status === 204 || response.status === 202) {
    return undefined as T
  }

  return response.json() as Promise<T>
}

async function refreshSession(): Promise<AuthenticationResponse | null> {
  if (!refreshInProgress) {
    refreshInProgress = fetch('/api/auth/refresh', {
      method: 'POST',
      credentials: 'include',
    })
      .then(async (response) => {
        if (response.status === 401) {
          setAccessToken(null)
          return null
        }

        const session = await parseResponse<AuthenticationResponse>(response)
        setAccessToken(session.accessToken)
        return session
      })
      .finally(() => {
        refreshInProgress = null
      })
  }

  return refreshInProgress
}

export async function authenticatedFetch(
  input: RequestInfo | URL,
  init: RequestInit = {},
): Promise<Response> {
  const headers = new Headers(init.headers)
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }

  const response = await fetch(input, {
    ...init,
    headers,
    credentials: 'include',
  })

  if (response.status !== 401 || String(input).includes('/api/auth/')) {
    return response
  }

  const session = await refreshSession()
  if (!session) {
    return response
  }

  const retryHeaders = new Headers(init.headers)
  retryHeaders.set('Authorization', `Bearer ${session.accessToken}`)
  return fetch(input, {
    ...init,
    headers: retryHeaders,
    credentials: 'include',
  })
}

export async function getSession(): Promise<AuthenticatedUser | null> {
  const session = await refreshSession()
  return session?.user ?? null
}

export async function login(values: LoginValues): Promise<AuthenticationResponse> {
  const response = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(values),
  })
  const session = await parseResponse<AuthenticationResponse>(response)
  setAccessToken(session.accessToken)
  return session
}

export async function logout(): Promise<void> {
  try {
    await fetch('/api/auth/logout', {
      method: 'POST',
      credentials: 'include',
    })
  } finally {
    setAccessToken(null)
  }
}

export async function changePassword(values: {
  currentPassword?: string
  newPassword: string
}): Promise<AuthenticationResponse> {
  const response = await authenticatedFetch('/api/auth/change-password', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(values),
  })
  const session = await parseResponse<AuthenticationResponse>(response)
  setAccessToken(session.accessToken)
  return session
}

export async function requestPasswordReset(email: string): Promise<void> {
  await parseResponse<void>(await fetch('/api/auth/forgot-password', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email }),
  }))
}

export async function resetPassword(values: PasswordResetValues): Promise<void> {
  await parseResponse<void>(await fetch('/api/auth/reset-password', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(values),
  }))
}
