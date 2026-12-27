import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import AuthCard from '../components/AuthCard'
import { useForgotPassword } from '../hooks/useAuth'
import { AuthError, buttonClass, inputClass, linkClass } from './LoginPage'

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [submitted, setSubmitted] = useState(false)
  const [error, setError] = useState('')
  const requestReset = useForgotPassword()

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    try {
      await requestReset.mutateAsync(email)
      setSubmitted(true)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Unable to process the request.')
    }
  }

  return (
    <AuthCard
      title="Forgot password"
      description="Enter the email address associated with your account. If it exists, we will send a password reset link."
    >
      {submitted ? (
        <div className="space-y-4">
          <p className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-3 text-sm text-emerald-800" role="status">
            If an account matches that email, a password reset link will be sent.
          </p>
          <Link className={linkClass} to="/login">Return to sign in</Link>
        </div>
      ) : (
        <form className="space-y-5" onSubmit={handleSubmit}>
          {error && <AuthError>{error}</AuthError>}
          <label className="grid gap-1.5 text-sm font-medium text-slate-700">
            Email
            <input
              autoComplete="email"
              className={inputClass}
              onChange={(event) => setEmail(event.target.value)}
              required
              type="email"
              value={email}
            />
          </label>
          <div className="flex items-center justify-between gap-3">
            <Link className={linkClass} to="/login">Back to sign in</Link>
            <button className={buttonClass} disabled={requestReset.isPending} type="submit">
              {requestReset.isPending ? 'Sending...' : 'Send reset link'}
            </button>
          </div>
        </form>
      )}
    </AuthCard>
  )
}
