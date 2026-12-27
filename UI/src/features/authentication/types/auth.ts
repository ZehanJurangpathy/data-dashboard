export type AuthenticatedUser = {
  id: string
  displayName: string
  email: string
  role: 'Viewer' | 'Analyst' | 'Admin'
  sqlEditorAuthorized: boolean
  mustChangePassword: boolean
}

export type AuthenticationResponse = {
  accessToken: string
  expiresAtUtc: string
  user: AuthenticatedUser
}

export type LoginValues = {
  email: string
  password: string
}

export type PasswordResetValues = {
  email: string
  token: string
  newPassword: string
  confirmPassword: string
}
