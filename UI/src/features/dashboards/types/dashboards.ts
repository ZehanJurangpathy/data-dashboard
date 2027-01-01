export type DashboardComponentType = 'Table' | 'Bar' | 'Line' | 'Pie' | 'Kpi' | 'Area' | 'Scatter'

export type DashboardComponent = {
  id: string
  savedQueryId: string
  type: DashboardComponentType
  title: string
  x: number
  y: number
  width: number
  height: number
  configuration: Record<string, unknown>
}

export type DashboardShare = {
  userId: string
  displayName: string
  email: string
  canEdit: boolean
}

export type Dashboard = {
  id: string
  name: string
  ownerUserId: string
  components: DashboardComponent[]
  shares: DashboardShare[]
  canEdit: boolean
  createdAtUtc: string
  updatedAtUtc: string
}

export type DashboardComponentRequest = {
  id?: string
  savedQueryId: string
  type: DashboardComponentType
  title: string
  x: number
  y: number
  width: number
  height: number
  configuration: Record<string, unknown>
}

export type DashboardShareRequest = {
  userId: string
  canEdit: boolean
}

export type SaveDashboardRequest = {
  name: string
  components: DashboardComponentRequest[]
  shares: DashboardShareRequest[]
}

export type ComponentData = {
  columns: string[]
  rows: Record<string, unknown>[]
  rowCount: number
  truncated: boolean
}
