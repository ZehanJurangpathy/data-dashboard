import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  changePassword,
  getSession,
  login,
  logout,
  requestPasswordReset,
  resetPassword,
} from '../api/authApi'
import type { LoginValues, PasswordResetValues } from '../types/auth'

export const sessionKey = ['authentication', 'session']

export function useSession() {
  return useQuery({
    queryKey: sessionKey,
    queryFn: getSession,
    retry: false,
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })
}

export function useLogin() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (values: LoginValues) => login(values),
    onSuccess: (session) => queryClient.setQueryData(sessionKey, session.user),
  })
}

export function useLogout() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: logout,
    onSettled: () => {
      queryClient.clear()
      queryClient.setQueryData(sessionKey, null)
    },
  })
}

export function useChangePassword() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: changePassword,
    onSuccess: (session) => queryClient.setQueryData(sessionKey, session.user),
  })
}

export function useForgotPassword() {
  return useMutation({
    mutationFn: (email: string) => requestPasswordReset(email),
  })
}

export function useResetPassword() {
  return useMutation({
    mutationFn: (values: PasswordResetValues) => resetPassword(values),
  })
}
