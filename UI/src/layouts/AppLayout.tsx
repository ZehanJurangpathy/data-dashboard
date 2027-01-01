import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useLogout, useSession } from '../features/authentication/hooks/useAuth'

const navigation = [
  { label: 'Overview', to: '/' },
  { label: 'Dashboards', to: '/dashboards' },
]

export default function AppLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const session = useSession()
  const logout = useLogout()
  const navigate = useNavigate()
  const visibleNavigation = session.data?.role === 'Admin'
    ? [
        ...navigation,
        { label: 'Query Builder', to: '/query-builder' },
        { label: 'Connections', to: '/connections' },
        { label: 'Audit log', to: '/audit' },
        { label: 'Users', to: '/users' },
      ]
    : session.data?.role === 'Analyst'
      ? [
          ...navigation,
          { label: 'Query Builder', to: '/query-builder' },
        ]
      : navigation

  function handleLogout() {
    logout.mutate(undefined, {
      onSettled: () => navigate('/login', { replace: true }),
    })
  }

  return (
    <div className="flex min-h-screen flex-col">
      <header className="sticky top-0 z-10 border-b border-slate-200 bg-white/95 backdrop-blur">
        <div className="mx-auto flex h-16 w-full max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
          <NavLink
            aria-label="Data.Dashboard.Ui home"
            className="flex items-center gap-3 rounded-lg outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
            end
            onClick={() => setMenuOpen(false)}
            to="/"
          >
            <span className="grid size-9 place-items-center rounded-xl bg-indigo-600 text-sm font-bold text-white">
              DD
            </span>
            <span className="text-sm font-semibold tracking-tight text-slate-900 sm:text-base">
              Data.Dashboard.Ui
            </span>
          </NavLink>

          <nav aria-label="Main navigation" className="hidden items-center gap-1 md:flex">
            {visibleNavigation.map((item) => (
              <NavItem key={item.to} {...item} />
            ))}
          </nav>

          <div className="flex items-center gap-3">
            <span className="hidden max-w-48 truncate text-xs text-slate-500 sm:block">
              {session.data?.email}
            </span>
            <button
              className="hidden rounded-lg border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 md:block"
              disabled={logout.isPending}
              onClick={handleLogout}
              type="button"
            >
              Sign out
            </button>
            <button
              aria-controls="mobile-navigation"
              aria-expanded={menuOpen}
              aria-label={menuOpen ? 'Close navigation menu' : 'Open navigation menu'}
              className="grid size-10 place-items-center rounded-lg text-slate-600 outline-none hover:bg-slate-100 focus-visible:ring-2 focus-visible:ring-indigo-500 md:hidden"
              onClick={() => setMenuOpen((open) => !open)}
              type="button"
            >
              {menuOpen ? <CloseIcon /> : <MenuIcon />}
            </button>
          </div>
        </div>

        {menuOpen && (
          <nav
            aria-label="Mobile navigation"
            className="border-t border-slate-200 bg-white px-4 py-3 md:hidden"
            id="mobile-navigation"
          >
            <div className="mx-auto flex max-w-7xl flex-col gap-1">
              {visibleNavigation.map((item) => (
                <NavItem
                  key={item.to}
                  {...item}
                  onNavigate={() => setMenuOpen(false)}
                />
              ))}
              <button
                className="rounded-lg px-3 py-2 text-left text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-slate-900"
                disabled={logout.isPending}
                onClick={() => {
                  setMenuOpen(false)
                  handleLogout()
                }}
                type="button"
              >
                Sign out
              </button>
            </div>
          </nav>
        )}
      </header>

      <main className="mx-auto flex w-full max-w-7xl flex-1 flex-col px-4 py-8 sm:px-6 sm:py-10 lg:px-8">
        <Outlet />
      </main>

      <footer className="border-t border-slate-200 bg-white">
        <div className="mx-auto w-full max-w-7xl px-4 py-4 text-xs text-slate-500 sm:px-6 lg:px-8">
          Data.Dashboard.Ui
        </div>
      </footer>
    </div>
  )
}

type NavItemProps = {
  label: string
  to: string
  onNavigate?: () => void
}

function NavItem({ label, onNavigate, to }: NavItemProps) {
  return (
    <NavLink
      className={({ isActive }) =>
        [
          'rounded-lg px-3 py-2 text-sm font-medium outline-none transition-colors focus-visible:ring-2 focus-visible:ring-indigo-500',
          isActive
            ? 'bg-indigo-50 text-indigo-700'
            : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900',
        ].join(' ')
      }
      end={to === '/'}
      onClick={onNavigate}
      to={to}
    >
      {label}
    </NavLink>
  )
}

function MenuIcon() {
  return (
    <svg
      aria-hidden="true"
      className="size-5"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      viewBox="0 0 24 24"
    >
      <path d="M4 7h16M4 12h16M4 17h16" strokeLinecap="round" />
    </svg>
  )
}

function CloseIcon() {
  return (
    <svg
      aria-hidden="true"
      className="size-5"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      viewBox="0 0 24 24"
    >
      <path d="m6 6 12 12M18 6 6 18" strokeLinecap="round" />
    </svg>
  )
}
