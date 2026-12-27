import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import AuthCard from '../components/AuthCard'
import { useLogin, useSession } from '../hooks/useAuth'

export default function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const loginMutation = useLogin()
  const sessionQuery = useSession()
  const navigate = useNavigate()
  const location = useLocation()
  const destination = (location.state as { from?: string } | null)?.from ?? '/'

  if (sessionQuery.isLoading) {
    return <AuthCard title="Sign in" description="Checking your session..."><p className="text-sm text-slate-500">Please wait.</p></AuthCard>
  }

  if (sessionQuery.data) {
    return <Navigate replace to={sessionQuery.data.mustChangePassword ? '/change-password' : '/'} />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    try {
      const session = await loginMutation.mutateAsync({ email, password })
      navigate(session.user.mustChangePassword ? '/change-password' : destination, { replace: true })
    } catch (loginError) {
      setError(loginError instanceof Error ? loginError.message : 'Unable to sign in.')
    }
  }

  return (
    <AuthCard
      title="Sign in"
      description="Use your account email and password to access Data Dashboard."
    >
      <form className="space-y-5" onSubmit={handleSubmit}>
        {error && <AuthError>{error}</AuthError>}
        <label className="grid gap-1.5 text-sm font-medium text-slate-700">
          Email
          <input
            autoComplete="username"
            className={inputClass}
            onChange={(event) => setEmail(event.target.value)}
            required
            type="email"
            value={email}
          />
        </label>
        <label className="grid gap-1.5 text-sm font-medium text-slate-700">
          Password
          <input
            autoComplete="current-password"
            className={inputClass}
            onChange={(event) => setPassword(event.target.value)}
            required
            type="password"
            value={password}
          />
        </label>
        <div className="flex items-center justify-between gap-3">
          <Link className={linkClass} to="/forgot-password">Forgot password?</Link>
          <button className={buttonClass} disabled={loginMutation.isPending} type="submit">
            {loginMutation.isPending ? 'Signing in...' : 'Sign in'}
          </button>
        </div>
      </form>
    </AuthCard>
  )
}

export const inputClass =
  'w-full rounded-lg border border-slate-300 px-3 py-2.5 font-normal outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100'
export const buttonClass =
  'rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60'
export const linkClass =
  'text-sm font-medium text-indigo-700 underline-offset-4 hover:underline'

export function AuthError({ children }: { children: string }) {
  return (
    <div className="rounded-lg border border-red-200 bg-red-50 px-3 py-2.5 text-sm text-red-700" role="alert">
      {children}
    </div>
  )
}
