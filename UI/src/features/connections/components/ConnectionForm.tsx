import { useState } from 'react'
import type {
  SqlServerConnection,
  SqlServerConnectionValues,
} from '../types/connection'

type ConnectionFormProps = {
  initialConnection?: SqlServerConnection
  onCancel: () => void
  onSubmit: (values: SqlServerConnectionValues) => Promise<void>
  onTest: (values: SqlServerConnectionValues) => Promise<void>
}

export default function ConnectionForm({
  initialConnection,
  onCancel,
  onSubmit,
  onTest,
}: ConnectionFormProps) {
  const [values, setValues] = useState<SqlServerConnectionValues>({
    name: initialConnection?.name ?? '',
    server: initialConnection?.server ?? '',
    database: initialConnection?.database ?? '',
    authenticationType: initialConnection?.authenticationType ?? 'SqlPassword',
    userName: initialConnection?.userName ?? '',
    password: '',
    isActive: initialConnection?.isActive ?? true,
  })
  const [error, setError] = useState('')
  const [isSaving, setIsSaving] = useState(false)
  const [isTesting, setIsTesting] = useState(false)
  const [testMessage, setTestMessage] = useState('')
  const usesSqlPassword = values.authenticationType === 'SqlPassword'

  function update<K extends keyof SqlServerConnectionValues>(
    key: K,
    value: SqlServerConnectionValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }))
    setError('')
    setTestMessage('')
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setIsSaving(true)
    try {
      await onSubmit(values)
    } catch (submitError) {
      setError((submitError as Error).message)
    } finally {
      setIsSaving(false)
    }
  }

  async function test() {
    setError('')
    setTestMessage('')
    setIsTesting(true)
    try {
      await onTest(values)
      setTestMessage('Connection succeeded.')
    } catch (testError) {
      setError((testError as Error).message)
    } finally {
      setIsTesting(false)
    }
  }

  return (
    <form className="space-y-4" onSubmit={(event) => void submit(event)}>
      <div className="grid gap-4 sm:grid-cols-2">
        <label className="space-y-1 text-sm font-medium text-slate-700">
          Connection name
          <input
            className="w-full rounded-lg border border-slate-300 px-3 py-2 font-normal"
            maxLength={200}
            onChange={(event) => update('name', event.target.value)}
            required
            value={values.name}
          />
        </label>
        <label className="space-y-1 text-sm font-medium text-slate-700">
          SQL Server
          <input
            className="w-full rounded-lg border border-slate-300 px-3 py-2 font-normal"
            onChange={(event) => update('server', event.target.value)}
            placeholder="server or server\\instance"
            required
            value={values.server}
          />
        </label>
        <label className="space-y-1 text-sm font-medium text-slate-700">
          Database
          <input
            className="w-full rounded-lg border border-slate-300 px-3 py-2 font-normal"
            onChange={(event) => update('database', event.target.value)}
            required
            value={values.database}
          />
        </label>
        <label className="space-y-1 text-sm font-medium text-slate-700">
          Authentication
          <select
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 font-normal"
            onChange={(event) => {
              const authenticationType = event.target.value as SqlServerConnectionValues['authenticationType']
              setValues((current) => ({
                ...current,
                authenticationType,
                userName: authenticationType === 'WindowsIntegrated' ? '' : current.userName,
                password: '',
              }))
            }}
            value={values.authenticationType}
          >
            <option value="SqlPassword">SQL username and password</option>
            <option value="WindowsIntegrated">Windows integrated (API service identity)</option>
          </select>
        </label>
        {usesSqlPassword && (
          <>
            <label className="space-y-1 text-sm font-medium text-slate-700">
              SQL username
              <input
                autoComplete="username"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 font-normal"
                maxLength={256}
                onChange={(event) => update('userName', event.target.value)}
                required
                value={values.userName}
              />
            </label>
            <label className="space-y-1 text-sm font-medium text-slate-700">
              Password {initialConnection && <span className="font-normal">(leave blank to keep saved password)</span>}
              <input
                autoComplete="new-password"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 font-normal"
                onChange={(event) => update('password', event.target.value)}
                required={
                  !initialConnection
                  || initialConnection.authenticationType !== 'SqlPassword'
                }
                type="password"
                value={values.password}
              />
            </label>
          </>
        )}
      </div>
      <label className="flex items-start gap-2 text-sm text-slate-700">
        <input
          checked={values.isActive}
          className="mt-1"
          onChange={(event) => update('isActive', event.target.checked)}
          type="checkbox"
        />
        Active and available for future query workflows
      </label>
      <p className="text-xs text-slate-500">
        Use a SQL Server account restricted to read-only access. TLS certificate validation is enabled.
        Windows integrated authentication uses the API process identity.
      </p>
      {error && <p className="text-sm text-red-700" role="alert">{error}</p>}
      {testMessage && <p className="text-sm text-emerald-700" role="status">{testMessage}</p>}
      <div className="flex flex-wrap gap-2">
        <button
          className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          disabled={isTesting || isSaving}
          onClick={() => void test()}
          type="button"
        >
          {isTesting ? 'Testing...' : 'Test connection'}
        </button>
        <button
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
          disabled={isSaving || isTesting}
          type="submit"
        >
          {isSaving ? 'Saving...' : initialConnection ? 'Save changes' : 'Save connection'}
        </button>
        <button
          className="rounded-lg px-4 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100"
          disabled={isSaving || isTesting}
          onClick={onCancel}
          type="button"
        >
          Cancel
        </button>
      </div>
    </form>
  )
}
