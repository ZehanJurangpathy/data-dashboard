import { useState, type FormEvent } from 'react'
import type { ApplicationUser, UserFormValues, UserRole } from '../types/user'

type UserFormProps = {
  initialUser?: ApplicationUser
  onCancel: () => void
  onSubmit: (values: UserFormValues) => Promise<void>
}

const emptyValues: UserFormValues = {
  displayName: '',
  email: '',
  role: 'Viewer',
  sqlEditorAuthorized: false,
  isActive: true,
}

export default function UserForm({
  initialUser,
  onCancel,
  onSubmit,
}: UserFormProps) {
  const [values, setValues] = useState<UserFormValues>(
    initialUser
      ? {
          displayName: initialUser.displayName,
          email: initialUser.email,
          role: initialUser.role,
          sqlEditorAuthorized: initialUser.sqlEditorAuthorized,
          isActive: initialUser.isActive,
        }
      : emptyValues,
  )
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSubmitting(true)
    setError('')

    try {
      await onSubmit(values)
    } catch (submissionError) {
      setError(
        submissionError instanceof Error
          ? submissionError.message
          : 'Unable to save the user.',
      )
    } finally {
      setSubmitting(false)
    }
  }

  function updateRole(role: UserRole) {
    setValues((current) => ({
      ...current,
      role,
      sqlEditorAuthorized:
        role === 'Analyst' ? current.sqlEditorAuthorized : false,
    }))
  }

  return (
    <form className="space-y-5" onSubmit={handleSubmit}>
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {error}
        </div>
      )}

      <div className="grid gap-4 sm:grid-cols-2">
        <label className="grid gap-1 text-sm font-medium text-slate-700">
          Display name
          <input
            className="rounded-lg border border-slate-300 px-3 py-2 font-normal outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
            value={values.displayName}
            onChange={(event) =>
              setValues((current) => ({
                ...current,
                displayName: event.target.value,
              }))
            }
            required
          />
        </label>

        <label className="grid gap-1 text-sm font-medium text-slate-700">
          Email
          <input
            className="rounded-lg border border-slate-300 px-3 py-2 font-normal outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
            type="email"
            value={values.email}
            onChange={(event) =>
              setValues((current) => ({
                ...current,
                email: event.target.value,
              }))
            }
            required
          />
        </label>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <label className="grid gap-1 text-sm font-medium text-slate-700">
          Role
          <select
            className="rounded-lg border border-slate-300 px-3 py-2 font-normal outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100"
            value={values.role}
            onChange={(event) => updateRole(event.target.value as UserRole)}
          >
            <option value="Viewer">Viewer</option>
            <option value="Analyst">Analyst</option>
            <option value="Admin">Admin</option>
          </select>
        </label>

        <label className="flex items-end gap-2 pb-2 text-sm font-medium text-slate-700">
          <input
            className="size-4"
            type="checkbox"
            checked={values.isActive}
            onChange={(event) =>
              setValues((current) => ({
                ...current,
                isActive: event.target.checked,
              }))
            }
          />
          Active
        </label>
      </div>

      <label className="flex items-start gap-2 text-sm font-medium text-slate-700">
        <input
          className="mt-0.5 size-4 disabled:cursor-not-allowed"
          type="checkbox"
          checked={values.sqlEditorAuthorized}
          disabled={values.role !== 'Analyst'}
          onChange={(event) =>
            setValues((current) => ({
              ...current,
              sqlEditorAuthorized: event.target.checked,
            }))
          }
        />
        <span>
          SQL editor authorized
          {values.role !== 'Analyst' && (
            <span className="block font-normal text-slate-500">
              Only analysts can receive SQL editor authorization.
            </span>
          )}
        </span>
      </label>

      <div className="flex justify-end gap-2">
        <button
          className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          type="button"
          onClick={onCancel}
        >
          Cancel
        </button>
        <button
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-60"
          disabled={submitting}
          type="submit"
        >
          {submitting ? 'Saving...' : 'Save user'}
        </button>
      </div>
    </form>
  )
}
