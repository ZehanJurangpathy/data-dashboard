import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import AuthCard from '../components/AuthCard'
import { useChangePassword } from '../hooks/useAuth'
import { AuthError, buttonClass, inputClass } from './LoginPage'

export default function ChangePasswordPage() {
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const changeMutation = useChangePassword()
  const navigate = useNavigate()

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    if (newPassword !== confirmPassword) {
      setError('The passwords do not match.')
      return
    }

    try {
      await changeMutation.mutateAsync({ newPassword })
      navigate('/', { replace: true })
    } catch (changeError) {
      setError(changeError instanceof Error ? changeError.message : 'Unable to change the password.')
    }
  }

  return (
    <AuthCard
      title="Set a new password"
      description="For your security, choose a new password before continuing."
    >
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
          <button className={buttonClass} disabled={changeMutation.isPending} type="submit">
            {changeMutation.isPending ? 'Saving...' : 'Save new password'}
          </button>
        </div>
      </form>
    </AuthCard>
  )
}
