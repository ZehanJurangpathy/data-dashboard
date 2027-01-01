import { createBrowserRouter } from 'react-router-dom'
import PlaceholderPage from '../components/PlaceholderPage'
import AppLayout from '../layouts/AppLayout'
import { ConnectionsPage } from '../features/connections'
import { AuditPage } from '../features/audit'
import UsersPage from '../features/users/pages/UsersPage'
import { QueryBuilderPage, SavedQueriesPage } from '../features/query-builder'
import {
  DashboardDetailPage,
  DashboardEditorPage,
  DashboardsPage,
} from '../features/dashboards'
import {
  ChangePasswordPage,
  ForgotPasswordPage,
  LoginPage,
  ProtectedRoute,
  ResetPasswordPage,
} from '../features/authentication'

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/forgot-password', element: <ForgotPasswordPage /> },
  { path: '/reset-password', element: <ResetPasswordPage /> },
  {
    path: '/change-password',
    element: (
      <ProtectedRoute>
        <ChangePasswordPage />
      </ProtectedRoute>
    ),
  },
  {
    element: (
      <ProtectedRoute>
        <AppLayout />
      </ProtectedRoute>
    ),
    children: [
      {
        index: true,
        element: (
          <PlaceholderPage
            title="Welcome to your workspace"
            description="Your dashboard workspace is ready for future features."
          />
        ),
      },
      {
        path: 'dashboards',
        element: <DashboardsPage />,
      },
      {
        path: 'dashboards/create',
        element: (
          <ProtectedRoute allowedRoles={['Admin', 'Analyst']}>
            <DashboardEditorPage />
          </ProtectedRoute>
        ),
      },
      {
        path: 'dashboards/:dashboardId',
        element: <DashboardDetailPage />,
      },
      {
        path: 'dashboards/:dashboardId/edit',
        element: (
          <ProtectedRoute allowedRoles={['Admin', 'Analyst']}>
            <DashboardEditorPage />
          </ProtectedRoute>
        ),
      },
      {
        path: 'query-builder',
        element: (
          <ProtectedRoute allowedRoles={['Admin', 'Analyst']}>
            <SavedQueriesPage />
          </ProtectedRoute>
        ),
      },
      {
        path: 'query-builder/create',
        element: (
          <ProtectedRoute allowedRoles={['Admin', 'Analyst']}>
            <QueryBuilderPage />
          </ProtectedRoute>
        ),
      },
      {
        path: 'query-builder/:queryId/edit',
        element: (
          <ProtectedRoute allowedRoles={['Admin', 'Analyst']}>
            <QueryBuilderPage />
          </ProtectedRoute>
        ),
      },
      {
        path: 'connections',
        element: <ProtectedRoute allowedRoles={['Admin']}><ConnectionsPage /></ProtectedRoute>,
      },
      {
        path: 'audit',
        element: <ProtectedRoute allowedRoles={['Admin']}><AuditPage /></ProtectedRoute>,
      },
      {
        path: 'users',
        element: <UsersPage />,
      },
      {
        path: '*',
        element: (
          <PlaceholderPage
            title="Page not found"
            description="This route is not part of the current application shell."
          />
        ),
      },
    ],
  },
])
