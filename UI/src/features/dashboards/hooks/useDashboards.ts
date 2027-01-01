import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createDashboard,
  deleteDashboard,
  getComponentData,
  getDashboard,
  getDashboards,
  getSharableUsers,
  updateDashboard,
} from '../api/dashboardsApi'
import type { SaveDashboardRequest } from '../types/dashboards'

export const dashboardsKey = ['dashboards']

export function useDashboards() {
  return useQuery({
    queryKey: dashboardsKey,
    queryFn: getDashboards,
  })
}

export function useDashboard(id?: string) {
  return useQuery({
    queryKey: [...dashboardsKey, id],
    queryFn: () => getDashboard(id!),
    enabled: Boolean(id),
  })
}

export function useSharableUsers() {
  return useQuery({
    queryKey: [...dashboardsKey, 'users'],
    queryFn: getSharableUsers,
  })
}

export function useCreateDashboard() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (request: SaveDashboardRequest) => createDashboard(request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dashboardsKey }),
  })
}

export function useUpdateDashboard() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, request }: { id: string; request: SaveDashboardRequest }) =>
      updateDashboard(id, request),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: dashboardsKey })
      queryClient.invalidateQueries({ queryKey: [...dashboardsKey, variables.id] })
    },
  })
}

export function useDeleteDashboard() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => deleteDashboard(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: dashboardsKey }),
  })
}

export function useComponentData(dashboardId: string, componentId: string) {
  return useQuery({
    queryKey: [...dashboardsKey, dashboardId, 'components', componentId],
    queryFn: () => getComponentData(dashboardId, componentId),
  })
}
