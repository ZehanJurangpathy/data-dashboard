import { useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  useAvailableConnections,
  usePreviewQuery,
  useQuerySchema,
  useSaveQuery,
  useSavedQuery,
  useUpdateQuery,
} from '../hooks/useQueryBuilder'
import type {
  Column,
  Filter,
  Join,
  Sort,
  TableReference,
  VisualQueryAggregate,
  VisualQueryFilterOperator,
  VisualQueryJoinType,
  VisualQuerySortDirection,
  SavedQuery,
} from '../types/queryBuilder'

const maximumPreviewRows = 30
const fieldClass =
  'mt-1 block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 shadow-sm outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20'
const buttonClass =
  'rounded-lg border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50'

function tableKey(table: TableReference) {
  return `${table.schema}.${table.name}`
}

function parseTableKey(value: string): TableReference {
  const separator = value.indexOf('.')
  return {
    schema: value.slice(0, separator),
    name: value.slice(separator + 1),
  }
}

export default function QueryBuilderPage() {
  const { queryId } = useParams<{ queryId: string }>()
  const savedQuery = useSavedQuery(queryId)

  if (queryId && savedQuery.isLoading) {
    return <p className="text-sm text-slate-500">Loading saved query...</p>
  }

  if (queryId && savedQuery.isError) {
    return (
      <div className="space-y-4">
        <p className="text-sm text-red-700" role="alert">{savedQuery.error.message}</p>
        <Link className="text-sm font-medium text-indigo-700 hover:text-indigo-800" to="/query-builder">
          Back to saved queries
        </Link>
      </div>
    )
  }

  if (queryId && !savedQuery.data) {
    return (
      <div className="space-y-4">
        <p className="text-sm text-red-700" role="alert">The saved query could not be found.</p>
        <Link className="text-sm font-medium text-indigo-700 hover:text-indigo-800" to="/query-builder">
          Back to saved queries
        </Link>
      </div>
    )
  }

  return <QueryBuilderEditor key={queryId ?? 'new'} savedQuery={savedQuery.data} />
}

function QueryBuilderEditor({ savedQuery }: { savedQuery?: SavedQuery }) {
  const queryId = savedQuery?.id
  const navigate = useNavigate()
  const connections = useAvailableConnections()
  const [connectionId, setConnectionId] = useState(savedQuery?.connectionId ?? '')
  const schema = useQuerySchema(connectionId || undefined)
  const preview = usePreviewQuery()
  const saveQuery = useSaveQuery()
  const updateQuery = useUpdateQuery()

  const [baseTable, setBaseTable] = useState<TableReference | null>(
    savedQuery?.definition.baseTable ?? null,
  )
  const [joins, setJoins] = useState<Join[]>(savedQuery?.definition.joins ?? [])
  const [columns, setColumns] = useState<Column[]>(savedQuery?.definition.columns ?? [])
  const [filters, setFilters] = useState<Filter[]>(savedQuery?.definition.filters ?? [])
  const [sorts, setSorts] = useState<Sort[]>(savedQuery?.definition.sorts ?? [])
  const [limit, setLimit] = useState(
    Math.min(maximumPreviewRows, savedQuery?.definition.limit ?? maximumPreviewRows),
  )
  const [queryName, setQueryName] = useState(savedQuery?.name ?? '')

  const [joinTable, setJoinTable] = useState('')
  const [joinLeftTable, setJoinLeftTable] = useState('')
  const [joinLeftColumn, setJoinLeftColumn] = useState('')
  const [joinRightColumn, setJoinRightColumn] = useState('')
  const [joinType, setJoinType] = useState<VisualQueryJoinType>('Inner')

  const [columnTable, setColumnTable] = useState('')
  const [columnName, setColumnName] = useState('')
  const [columnAlias, setColumnAlias] = useState('')
  const [columnAggregate, setColumnAggregate] = useState<VisualQueryAggregate | ''>('')

  const [filterTable, setFilterTable] = useState('')
  const [filterColumn, setFilterColumn] = useState('')
  const [filterOperator, setFilterOperator] =
    useState<VisualQueryFilterOperator>('Equal')
  const [filterValue, setFilterValue] = useState('')

  const [sortTable, setSortTable] = useState('')
  const [sortColumn, setSortColumn] = useState('')
  const [sortDirection, setSortDirection] =
    useState<VisualQuerySortDirection>('Ascending')

  const tables = schema.data ?? []
  const tableOptions = useMemo(
    () => [baseTable, ...joins.map((join) => join.table)].filter(Boolean) as TableReference[],
    [baseTable, joins],
  )

  function currentDefinition() {
    if (!connectionId || !baseTable) {
      throw new Error('Select a connection and base table.')
    }
    if (columns.length === 0) {
      throw new Error('Add at least one output column.')
    }
    return {
      connectionId,
      baseTable,
      joins,
      columns,
      filters,
      sorts,
      limit: Math.min(maximumPreviewRows, Math.max(1, limit)),
    }
  }

  function handleConnectionChange(value: string) {
    setConnectionId(value)
    setBaseTable(null)
    setJoins([])
    setColumns([])
    setFilters([])
    setSorts([])
  }

  function handlePreview() {
    preview.mutate(currentDefinition())
  }

  function handleSave() {
    if (queryId) {
      updateQuery.mutate({
        id: queryId,
        name: queryName,
        definition: currentDefinition(),
      })
    } else {
      saveQuery.mutate({
        name: queryName,
        definition: currentDefinition(),
      }, {
        onSuccess: (query) => navigate(`/query-builder/${query.id}/edit`, { replace: true }),
      })
    }
  }

  function findTable(value: string) {
    if (!value) return undefined
    const reference = parseTableKey(value)
    return tables.find(
      (table) => table.schema === reference.schema && table.name === reference.name,
    )
  }

  function getColumns(value: string) {
    return findTable(value)?.columns ?? []
  }

  function addJoin(event: FormEvent) {
    event.preventDefault()
    if (!joinTable || !joinLeftTable || !joinLeftColumn || !joinRightColumn) return
    setJoins((current) => [
      ...current,
      {
        type: joinType,
        table: parseTableKey(joinTable),
        leftTable: parseTableKey(joinLeftTable),
        leftColumn: joinLeftColumn,
        rightColumn: joinRightColumn,
      },
    ])
  }

  function addColumn(event: FormEvent) {
    event.preventDefault()
    if (!columnTable || !columnName) return
    setColumns((current) => [
      ...current,
      {
        table: parseTableKey(columnTable),
        name: columnName,
        alias: columnAlias.trim() || null,
        aggregate: columnAggregate || null,
      },
    ])
  }

  function addFilter(event: FormEvent) {
    event.preventDefault()
    if (!filterTable || !filterColumn) return
    const needsValue =
      filterOperator !== 'IsNull' && filterOperator !== 'IsNotNull'
    const values = needsValue
      ? filterOperator === 'In'
        ? filterValue.split(',').map((value) => value.trim()).filter(Boolean)
        : [filterValue]
      : null
    setFilters((current) => [
      ...current,
      {
        table: parseTableKey(filterTable),
        column: filterColumn,
        operator: filterOperator,
        values,
      },
    ])
  }

  function handleAddSort(event: FormEvent) {
    event.preventDefault()
    if (!sortTable || !sortColumn) return
    setSorts((current) => [
      ...current,
      {
        table: parseTableKey(sortTable),
        column: sortColumn,
        direction: sortDirection,
      },
    ])
  }

  const result = preview.data
  const operationError = preview.error?.message
    ?? saveQuery.error?.message
    ?? updateQuery.error?.message
  const previewDisabled =
    preview.isPending || !connectionId || !baseTable || columns.length === 0

  return (
    <div className="space-y-6">
      <header>
        <Link className="text-sm font-medium text-indigo-700 hover:text-indigo-800" to="/query-builder">
          Back to saved queries
        </Link>
        <h1 className="mt-3 text-2xl font-semibold text-slate-900">
          {queryId ? 'Edit query' : 'Create query'}
        </h1>
        <p className="mt-1 text-sm text-slate-500">
          Build a read-only query and preview up to {maximumPreviewRows} rows.
        </p>
      </header>

      <section className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 md:grid-cols-3">
        <label className="text-sm font-medium text-slate-700">
          SQL Server connection
          <select
            className={fieldClass}
            value={connectionId}
            onChange={(event) => handleConnectionChange(event.target.value)}
          >
            <option value="">Select a connection</option>
            {connections.data?.map((connection) => (
              <option key={connection.id} value={connection.id}>{connection.name}</option>
            ))}
          </select>
        </label>
        <label className="text-sm font-medium text-slate-700">
          Base table or view
          <select
            className={fieldClass}
            disabled={!connectionId || schema.isLoading}
            value={baseTable ? tableKey(baseTable) : ''}
            onChange={(event) =>
              setBaseTable(event.target.value ? parseTableKey(event.target.value) : null)
            }
          >
            <option value="">Select a base table</option>
            {tables.map((table) => (
              <option key={`${table.schema}.${table.name}`} value={`${table.schema}.${table.name}`}>
                {table.schema}.{table.name} ({table.type})
              </option>
            ))}
          </select>
          {connectionId && schema.isLoading && (
            <span className="mt-1 block text-xs text-slate-500">Loading tables and columns...</span>
          )}
        </label>
        <label className="text-sm font-medium text-slate-700">
          Result limit
          <input
            className={fieldClass}
            max={maximumPreviewRows}
            min={1}
            type="number"
            value={limit}
            onChange={(event) => setLimit(Number(event.target.value))}
          />
        </label>
      </section>

      {schema.isError && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">
          <span>{schema.error.message} Check the connection and that its SQL Server login can view database metadata.</span>
          <button className="rounded-md border border-red-300 px-3 py-1.5 font-medium hover:bg-red-100" onClick={() => void schema.refetch()} type="button">
            Retry
          </button>
        </div>
      )}
      {connectionId && !schema.isLoading && !schema.isError && tables.length === 0 && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800">
          <span>No tables or views are visible. Check that the selected database contains user tables and that the connection login has permission to view their metadata.</span>
          <button className="rounded-md border border-amber-300 px-3 py-1.5 font-medium hover:bg-amber-100" onClick={() => void schema.refetch()} type="button">
            Refresh
          </button>
        </div>
      )}

      {connectionId && baseTable && (
        <div className="grid gap-4 lg:grid-cols-2">
          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="font-semibold text-slate-900">Joins</h2>
            <p className="mt-1 text-sm text-slate-500">
              Optional. Leave this section empty to query only the base table.
            </p>
            <form className="mt-3 grid gap-3 md:grid-cols-2" onSubmit={addJoin}>
              <label className="text-sm text-slate-700">
                Join type
                <select className={fieldClass} value={joinType} onChange={(event) => setJoinType(event.target.value as VisualQueryJoinType)}>
                  <option>Inner</option><option>Left</option><option>Right</option>
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Joined table
                <select className={fieldClass} value={joinTable} onChange={(event) => setJoinTable(event.target.value)}>
                  <option value="">Select table</option>
                  {tables.map((table) => (
                    <option key={`${table.schema}.${table.name}`} value={`${table.schema}.${table.name}`}>
                      {table.schema}.{table.name}
                    </option>
                  ))}
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Left table
                <select className={fieldClass} value={joinLeftTable} onChange={(event) => setJoinLeftTable(event.target.value)}>
                  <option value="">Select table</option>
                  {[baseTable, ...joins.map((join) => join.table)].map((table) => (
                    <option key={tableKey(table)} value={tableKey(table)}>{tableKey(table)}</option>
                  ))}
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Left column
                <select className={fieldClass} value={joinLeftColumn} onChange={(event) => setJoinLeftColumn(event.target.value)}>
                  <option value="">Select column</option>
                  {getColumns(joinLeftTable).map((column) => <option key={column.name}>{column.name}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Right column
                <select className={fieldClass} value={joinRightColumn} onChange={(event) => setJoinRightColumn(event.target.value)}>
                  <option value="">Select column</option>
                  {getColumns(joinTable).map((column) => <option key={column.name}>{column.name}</option>)}
                </select>
              </label>
              <button className={`${buttonClass} self-end`} type="submit">Add join</button>
            </form>
            {joins.length > 0 && (
              <ul className="mt-3 space-y-2 text-sm text-slate-600">
                {joins.map((join, index) => (
                  <li key={index} className="flex justify-between gap-2 rounded bg-slate-50 px-3 py-2">
                    <span>{join.type} join {tableKey(join.table)} on {join.leftColumn} = {join.rightColumn}</span>
                    <button type="button" className="text-red-600" onClick={() => setJoins((items) => items.filter((_, itemIndex) => itemIndex !== index))}>Remove</button>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="font-semibold text-slate-900">Columns</h2>
            <form className="mt-3 grid gap-3 md:grid-cols-2" onSubmit={addColumn}>
              <label className="text-sm text-slate-700">
                Table
                <select className={fieldClass} value={columnTable} onChange={(event) => setColumnTable(event.target.value)}>
                  <option value="">Select table</option>
                  {tableOptions.map((table) => (
                    <option key={tableKey(table)} value={tableKey(table)}>{tableKey(table)}</option>
                  ))}
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Column
                <select className={fieldClass} value={columnName} onChange={(event) => setColumnName(event.target.value)}>
                  <option value="">Select column</option>
                  {getColumns(columnTable).map((column) => <option key={column.name}>{column.name}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Aggregate
                <select className={fieldClass} value={columnAggregate} onChange={(event) => setColumnAggregate(event.target.value as VisualQueryAggregate | '')}>
                  <option value="">None</option>
                  <option>Count</option><option>Sum</option><option>Average</option><option>Minimum</option><option>Maximum</option>
                </select>
              </label>
              <label className="text-sm text-slate-700">
                Alias
                <input className={fieldClass} value={columnAlias} onChange={(event) => setColumnAlias(event.target.value)} />
              </label>
              <button className={`${buttonClass} self-end`} type="submit">Add column</button>
            </form>
            <ColumnList items={columns} onRemove={(index) => setColumns((items) => items.filter((_, itemIndex) => itemIndex !== index))} />
          </section>

          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="font-semibold text-slate-900">Filters</h2>
            <form className="mt-3 grid gap-3 md:grid-cols-2" onSubmit={addFilter}>
              <label className="text-sm text-slate-700">Table
                <select className={fieldClass} value={filterTable} onChange={(event) => setFilterTable(event.target.value)}>
                  <option value="">Select table</option>
                  {tableOptions.map((table) => <option key={tableKey(table)} value={tableKey(table)}>{tableKey(table)}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">Column
                <select className={fieldClass} value={filterColumn} onChange={(event) => setFilterColumn(event.target.value)}>
                  <option value="">Select column</option>
                  {getColumns(filterTable).map((column) => <option key={column.name}>{column.name}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">Operator
                <select className={fieldClass} value={filterOperator} onChange={(event) => setFilterOperator(event.target.value as VisualQueryFilterOperator)}>
                  <option>Equal</option><option>NotEqual</option><option>In</option><option>Contains</option><option>StartsWith</option>
                  <option>IsNull</option><option>IsNotNull</option><option>GreaterThan</option>
                  <option>GreaterThanOrEqual</option><option>LessThan</option><option>LessThanOrEqual</option>
                </select>
              </label>
              {filterOperator !== 'IsNull' && filterOperator !== 'IsNotNull' && (
                <label className="text-sm text-slate-700">Value
                  <input className={fieldClass} value={filterValue} onChange={(event) => setFilterValue(event.target.value)} />
                </label>
              )}
              <button className={`${buttonClass} self-end`} type="submit">Add filter</button>
            </form>
            {filters.length > 0 && (
              <ul className="mt-3 space-y-2 text-sm text-slate-600">
                {filters.map((filter, index) => (
                  <li key={index} className="flex justify-between gap-2 rounded bg-slate-50 px-3 py-2">
                    <span>{tableKey(filter.table)}.{filter.column} {filter.operator} {filter.values?.join(', ')}</span>
                    <button type="button" className="text-red-600" onClick={() => setFilters((items) => items.filter((_, itemIndex) => itemIndex !== index))}>Remove</button>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="font-semibold text-slate-900">Sorting</h2>
            <form className="mt-3 grid gap-3 md:grid-cols-2" onSubmit={handleAddSort}>
              <label className="text-sm text-slate-700">Table
                <select className={fieldClass} value={sortTable} onChange={(event) => setSortTable(event.target.value)}>
                  <option value="">Select table</option>
                  {tableOptions.map((table) => <option key={tableKey(table)} value={tableKey(table)}>{tableKey(table)}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">Column
                <select className={fieldClass} value={sortColumn} onChange={(event) => setSortColumn(event.target.value)}>
                  <option value="">Select column</option>
                  {getColumns(sortTable).map((column) => <option key={column.name}>{column.name}</option>)}
                </select>
              </label>
              <label className="text-sm text-slate-700">Direction
                <select className={fieldClass} value={sortDirection} onChange={(event) => setSortDirection(event.target.value as VisualQuerySortDirection)}>
                  <option>Ascending</option><option>Descending</option>
                </select>
              </label>
              <button className={`${buttonClass} self-end`} type="submit">Add sort</button>
            </form>
            {sorts.length > 0 && (
              <ul className="mt-3 space-y-2 text-sm text-slate-600">
                {sorts.map((sort, index) => (
                  <li key={index} className="flex justify-between gap-2 rounded bg-slate-50 px-3 py-2">
                    <span>{tableKey(sort.table)}.{sort.column} {sort.direction}</span>
                    <button type="button" className="text-red-600" onClick={() => setSorts((items) => items.filter((_, itemIndex) => itemIndex !== index))}>Remove</button>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}

      {connectionId && baseTable && (
        <section className="flex flex-wrap items-end gap-3 rounded-xl border border-slate-200 bg-white p-5">
          <label className="min-w-64 flex-1 text-sm font-medium text-slate-700">
            Query name
            <input className={fieldClass} value={queryName} onChange={(event) => setQueryName(event.target.value)} />
          </label>
          <button className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-50" disabled={previewDisabled} onClick={handlePreview} type="button">
            {preview.isPending ? 'Running...' : 'Preview'}
          </button>
          <button className={buttonClass} disabled={!queryName.trim() || columns.length === 0 || saveQuery.isPending || updateQuery.isPending} onClick={handleSave} type="button">
            {queryId ? 'Update query' : 'Save query'}
          </button>
        </section>
      )}

      {connectionId && baseTable && columns.length === 0 && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800">
          Add at least one output column in the Columns section before previewing or saving.
        </div>
      )}

      {operationError && (
        <div className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">{operationError}</div>
      )}

      {result && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
          <div className="flex items-center justify-between border-b border-slate-200 px-5 py-3">
            <h2 className="font-semibold text-slate-900">Preview results</h2>
            <span className="text-xs text-slate-500">{result.rowCount} rows{result.truncated ? ' (limit reached)' : ''}</span>
          </div>
          <div className="overflow-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50">
                <tr>
                  {result.columns.map((column) => (
                    <th key={column} className="whitespace-nowrap px-4 py-3 text-left font-medium text-slate-600">{column}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {result.rows.map((row, rowIndex) => (
                  <tr key={rowIndex}>
                    {result.columns.map((column) => (
                      <td key={column} className="whitespace-nowrap px-4 py-3 text-slate-700">
                        {String(row[column] ?? '')}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  )
}

function ColumnList({ items, onRemove }: { items: Column[]; onRemove: (index: number) => void }) {
  if (items.length === 0) return null
  return (
    <ul className="mt-3 space-y-2 text-sm text-slate-600">
      {items.map((column, index) => (
        <li key={index} className="flex justify-between gap-2 rounded bg-slate-50 px-3 py-2">
          <span>{tableKey(column.table)}.{column.name}{column.aggregate ? ` (${column.aggregate})` : ''}{column.alias ? ` AS ${column.alias}` : ''}</span>
          <button type="button" className="text-red-600" onClick={() => onRemove(index)}>Remove</button>
        </li>
      ))}
    </ul>
  )
}
