import { useState } from 'react'
import {
  useCreateUser,
  useDeleteUser,
  useUpdateUser,
  useUsers,
} from '../hooks/useUsers'
import type { ApplicationUser, UserFormValues } from '../types/user'
import UserForm from '../components/UserForm'
import UsersTable from '../components/UsersTable'

export default function UsersPage() {
  const usersQuery = useUsers()
  const createUser = useCreateUser()
  const updateUser = useUpdateUser()
  const deleteUser = useDeleteUser()
  const [editingUser, setEditingUser] = useState<ApplicationUser>()
  const [showForm, setShowForm] = useState(false)

  async function saveUser(values: UserFormValues) {
    if (editingUser) {
      await updateUser.mutateAsync({ id: editingUser.id, values })
    } else {
      await createUser.mutateAsync(values)
    }

    setEditingUser(undefined)
    setShowForm(false)
  }

  async function confirmDelete(user: ApplicationUser) {
    if (window.confirm(`Delete ${user.displayName}?`)) {
      await deleteUser.mutateAsync(user.id)
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold text-slate-950">Users</h1>
          <p className="mt-1 text-sm text-slate-600">
            Manage application roles and SQL editor authorization.
          </p>
        </div>
        <button
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
          onClick={() => {
            setEditingUser(undefined)
            setShowForm(true)
          }}
          type="button"
        >
          Add user
        </button>
      </div>

      {showForm && (
        <section className="rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="mb-4 text-lg font-semibold text-slate-900">
            {editingUser ? 'Edit user' : 'Create user'}
          </h2>
          <UserForm
            initialUser={editingUser}
            onCancel={() => {
              setEditingUser(undefined)
              setShowForm(false)
            }}
            onSubmit={saveUser}
          />
        </section>
      )}

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        {usersQuery.isLoading && (
          <div className="px-4 py-8 text-sm text-slate-500">Loading users...</div>
        )}
        {usersQuery.isError && (
          <div className="px-4 py-8 text-sm text-red-700">
            {(usersQuery.error as Error).message}
          </div>
        )}
        {usersQuery.isSuccess && (
          <UsersTable
            users={usersQuery.data}
            onDelete={(user) => void confirmDelete(user)}
            onEdit={(user) => {
              setEditingUser(user)
              setShowForm(true)
            }}
          />
        )}
      </section>
    </div>
  )
}
