import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createConnection,
  getConnections,
  setConnectionActive,
  testConnection,
  updateConnection,
} from '../api/connectionsApi'
import type { SqlServerConnectionValues } from '../types/connection'

const connectionsKey = ['connections']

export function useConnections() {
  return useQuery({
    queryKey: connectionsKey,
    queryFn: getConnections,
  })
}

export function useCreateConnection() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (values: SqlServerConnectionValues) => createConnection(values),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: connectionsKey }),
  })
}

export function useUpdateConnection() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, values }: { id: string; values: SqlServerConnectionValues }) =>
      updateConnection(id, values),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: connectionsKey }),
  })
}

export function useSetConnectionActive() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      setConnectionActive(id, isActive),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: connectionsKey }),
  })
}

export function useTestConnection() {
  return useMutation({
    mutationFn: (values: SqlServerConnectionValues) => testConnection(values),
  })
}
