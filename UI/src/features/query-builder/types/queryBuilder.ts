export type VisualQueryJoinType = 'Inner' | 'Left' | 'Right'
export type VisualQueryFilterOperator =
  | 'Equal'
  | 'NotEqual'
  | 'In'
  | 'Contains'
  | 'StartsWith'
  | 'IsNull'
  | 'IsNotNull'
  | 'GreaterThan'
  | 'GreaterThanOrEqual'
  | 'LessThan'
  | 'LessThanOrEqual'
export type VisualQueryAggregate = 'Count' | 'Sum' | 'Average' | 'Minimum' | 'Maximum'
export type VisualQuerySortDirection = 'Ascending' | 'Descending'

export type TableReference = {
  schema: string
  name: string
}

export type Join = {
  type: VisualQueryJoinType
  table: TableReference
  leftTable: TableReference
  leftColumn: string
  rightColumn: string
}

export type Column = {
  table: TableReference
  name: string
  alias: string | null
  aggregate: VisualQueryAggregate | null
}

export type Filter = {
  table: TableReference
  column: string
  operator: VisualQueryFilterOperator
  values: unknown[] | null
}

export type Sort = {
  table: TableReference
  column: string
  direction: VisualQuerySortDirection
}

export type VisualQueryDefinition = {
  connectionId: string
  baseTable: TableReference
  joins: Join[]
  columns: Column[]
  filters: Filter[]
  sorts: Sort[]
  limit: number
}

export type ColumnMetadata = {
  name: string
  dataType: string
  isNullable: boolean
  isPrimaryKey: boolean
}

export type SchemaTable = {
  schema: string
  name: string
  type: 'Table' | 'View'
  columns: ColumnMetadata[]
}

export type QueryPreview = {
  columns: string[]
  rows: Record<string, unknown>[]
  rowCount: number
  truncated: boolean
}

export type SavedQuery = {
  id: string
  name: string
  connectionId: string
  definition: VisualQueryDefinition
  createdAtUtc: string
  updatedAtUtc: string
}

export type ConnectionOption = {
  id: string
  name: string
}
