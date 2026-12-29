export type SqlServerAuthenticationType = 'SqlPassword' | 'WindowsIntegrated'

export type SqlServerConnection = {
  id: string
  name: string
  server: string
  database: string
  authenticationType: SqlServerAuthenticationType
  userName: string | null
  isActive: boolean
  createdAtUtc: string
  updatedAtUtc: string
}

export type SqlServerConnectionValues = {
  name: string
  server: string
  database: string
  authenticationType: SqlServerAuthenticationType
  userName: string
  password: string
  isActive: boolean
}

export type ConnectionTestResult = {
  succeeded: boolean
  message: string
}
