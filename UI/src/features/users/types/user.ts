export type UserRole = 'Viewer' | 'Analyst' | 'Admin'

export type ApplicationUser = {
  id: string
  displayName: string
  email: string
  role: UserRole
  sqlEditorAuthorized: boolean
  isActive: boolean
}

export type UserFormValues = Omit<ApplicationUser, 'id'>
