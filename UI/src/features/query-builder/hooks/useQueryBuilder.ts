import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  deleteQuery,
  getAvailableConnections,
  getSavedQuery,
  getQuerySchema,
  getSavedQueries,
  previewQuery,
  saveQuery,
  updateQuery,
} from '../api/queryBuilderApi'
import type { VisualQueryDefinition } from '../types/queryBuilder'

const savedQueriesKey = ['query-builder', 'saved']

export function useAvailableConnections() {
  return useQuery({
    queryKey: ['query-builder', 'connections'],
    queryFn: getAvailableConnections,
  })
}

export function useQuerySchema(connectionId?: string) {
  return useQuery({
    queryKey: ['query-builder', 'schema', connectionId],
    queryFn: () => getQuerySchema(connectionId!),
    enabled: Boolean(connectionId),
    staleTime: 5 * 60 * 1000,
  })
}

export function useSavedQueries(connectionId?: string) {
  return useQuery({
    queryKey: [...savedQueriesKey, connectionId],
    queryFn: () => getSavedQueries(connectionId),
  })
}

export function useSavedQuery(id?: string) {
  return useQuery({
    queryKey: [...savedQueriesKey, 'detail', id],
    queryFn: () => getSavedQuery(id!),
    enabled: Boolean(id),
  })
}

export function usePreviewQuery() {
  return useMutation({
    mutationFn: (definition: VisualQueryDefinition) => previewQuery(definition),
  })
}

export function useSaveQuery() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ name, definition }: { name: string; definition: VisualQueryDefinition }) =>
      saveQuery(name, definition),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savedQueriesKey }),
  })
}

export function useUpdateQuery() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, name, definition }: {
      id: string
      name: string
      definition: VisualQueryDefinition
    }) => updateQuery(id, name, definition),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savedQueriesKey }),
  })
}

export function useDeleteQuery() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => deleteQuery(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: savedQueriesKey }),
  })
}
