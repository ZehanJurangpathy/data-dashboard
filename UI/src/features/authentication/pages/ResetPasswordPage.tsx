import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import AuthCard from '../components/AuthCard'
import { useResetPassword } from '../hooks/useAuth'
import { AuthError, buttonClass, inputClass, linkClass } from './LoginPage'

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams()
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const [completed, setCompleted] = useState(false)
  const [invalidLink, setInvalidLink] = useState(false)
  const resetMutation = useResetPassword()
  const email = searchParams.get('email') ?? ''
  const token = searchParams.get('token') ?? ''

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    if (newPassword !== confirmPassword) {
      setError('The passwords do not match.')
      return
    }

    try {
      await resetMutation.mutateAsync({ email, token, newPassword, confirmPassword })
      setCompleted(true)
    } catch (resetError) {
      const message = resetError instanceof Error ? resetError.message : 'Unable to reset the password.'
      setError(message)
      setInvalidLink(message.toLowerCase().includes('no longer valid'))
    }
  }

  return (
    <AuthCard
      title="Reset password"
      description="Choose a new password with 8–16 characters."
    >
      {completed ? (
        <div className="space-y-4">
          <p className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-3 text-sm text-emerald-800" role="status">
            Your password has been reset. Sign in with your new password.
          </p>
          <Link className={linkClass} to="/login">Return to sign in</Link>
        </div>
      ) : !email || !token || invalidLink ? (
        <div className="space-y-4">
          <AuthError>{error || 'This password reset link is no longer valid. Request a new link to reset your password.'}</AuthError>
          <Link className={linkClass} to="/forgot-password">Request another reset link</Link>
        </div>
      ) : (
        <form className="space-y-5" onSubmit={handleSubmit}>
          {error && <AuthError>{error}</AuthError>}
          <label className="grid gap-1.5 text-sm font-medium text-slate-700">
            New password
            <input
              autoComplete="new-password"
              className={inputClass}
              maxLength={16}
              minLength={8}
              onChange={(event) => setNewPassword(event.target.value)}
              required
              type="password"
              value={newPassword}
            />
          </label>
          <label className="grid gap-1.5 text-sm font-medium text-slate-700">
            Re-enter new password
            <input
              autoComplete="new-password"
              className={inputClass}
              maxLength={16}
              minLength={8}
              onChange={(event) => setConfirmPassword(event.target.value)}
              required
              type="password"
              value={confirmPassword}
            />
          </label>
          <p className="text-xs text-slate-500">Use 8–16 characters. No specific character types are required.</p>
          <div className="flex justify-end">
            <button className={buttonClass} disabled={resetMutation.isPending} type="submit">
              {resetMutation.isPending ? 'Resetting...' : 'Reset password'}
            </button>
          </div>
        </form>
      )}
    </AuthCard>
  )
}
