import { useEffect, useState, type ReactNode } from 'react'
import { NavLink, Outlet, useLocation, Link } from 'react-router-dom'
import { useAuthStore } from '../../../features/auth/store/authStore'
import { permissions } from '../../../features/auth/permissions'
import { Button } from '../../../design-system/components/Button'
import { TenantContextSelector } from '../../../features/dashboard/components/TenantContextSelector'
import { useTenantContextStore } from '../../../features/dashboard/store/tenantContextStore'
import { toastBus } from '../Toast/toastBus'
import { t } from '../../../i18n'
function Icon({ children }: { children: ReactNode }) {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" className="h-5 w-5 shrink-0" aria-hidden="true">
      {children}
    </svg>
  )
}
const navigationItems = [
  {
    to: '/',
    label: 'Dashboard',
    icon: (
      <Icon>
        <path d="M3 13h8V3H3v10Zm10 8h8V11h-8v10ZM3 21h8v-6H3v6Zm10-12h8V3h-8v6Z" />
      </Icon>
    ),
  },
  {
    to: '/gate',
    label: 'Gate desk',
    icon: (
      <Icon>
        <path d="M4 21V8l8-5 8 5v13" />
        <path d="M9 21v-7h6v7" />
      </Icon>
    ),
  },
  {
    to: '/gate-records',
    label: 'Gate records',
    icon: (
      <Icon>
        <path d="M9 4h6l1 2h3v15H5V6h3l1-2Z" />
        <path d="M9 11h6M9 15h6" />
      </Icon>
    ),
  },
  {
    to: '/helpdesk',
    label: 'Helpdesk',
    icon: (
      <Icon>
        <path d="M4 13a8 8 0 0 1 16 0" />
        <path d="M4 13v3a2 2 0 0 0 2 2h1v-6H6a2 2 0 0 0-2 2ZM20 13v3a2 2 0 0 1-2 2h-1v-6h1a2 2 0 0 1 2 2Z" />
        <path d="M17 18a5 5 0 0 1-5 3" />
      </Icon>
    ),
  },
  {
    to: '/billing',
    label: 'Billing',
    icon: (
      <Icon>
        <path d="M6 3h12v18l-3-2-3 2-3-2-3 2V3Z" />
        <path d="M9 8h6M9 12h6M9 16h3" />
      </Icon>
    ),
  },
  {
    to: '/memberships',
    label: 'Memberships',
    icon: (
      <Icon>
        <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
        <circle cx="9" cy="7" r="4" />
      </Icon>
    ),
  },
  {
    to: '/buildings',
    label: 'Buildings',
    icon: (
      <Icon>
        <path d="M3 21h18M6 21V5h12v16M9 9h2M13 9h2M9 13h2M13 13h2" />
      </Icon>
    ),
  },
  {
    to: '/units',
    label: 'Units',
    icon: (
      <Icon>
        <path d="M4 21V3h16v18M8 7h8M8 11h8M8 15h8" />
      </Icon>
    ),
  },
  {
    to: '/residents',
    label: 'Residents',
    icon: (
      <Icon>
        <circle cx="9" cy="7" r="4" />
        <path d="M2 21v-2a7 7 0 0 1 14 0v2M17 11h5M19.5 8.5v5" />
      </Icon>
    ),
  },
  {
    to: '/resident-reports',
    label: 'Resident Reports',
    icon: (
      <Icon>
        <path d="M4 19V9M10 19V5M16 19v-7M22 19H2" />
      </Icon>
    ),
  },
  {
    to: '/activity-log',
    label: 'Activity Log',
    icon: (
      <Icon>
        <path d="M12 8v4l3 2" />
        <circle cx="12" cy="12" r="9" />
      </Icon>
    ),
  },
  {
    to: '/communities',
    label: 'Communities',
    icon: (
      <Icon>
        <path d="M3 21h18M5 21V9l7-4 7 4v12M9 21v-6h6v6" />
      </Icon>
    ),
  },
  {
    to: '/organizations',
    label: 'Organizations',
    icon: (
      <Icon>
        <path d="M3 21h18M5 21V7l7-4 7 4v14M8 11h2M14 11h2M8 15h2M14 15h2" />
      </Icon>
    ),
  },
  {
    to: '/users',
    label: 'Users',
    icon: (
      <Icon>
        <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
        <circle cx="9" cy="7" r="4" />
        <path d="M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" />
      </Icon>
    ),
  },
  {
    to: '/roles',
    label: 'Roles',
    icon: (
      <Icon>
        <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10Z" />
        <path d="m9 12 2 2 4-4" />
      </Icon>
    ),
  },
  {
    to: '/permissions',
    label: 'Permissions',
    icon: (
      <Icon>
        <circle cx="8" cy="15" r="4" />
        <path d="m10.85 12.15 5.3-5.3M18 5l1 1M15 8l1 1" />
      </Icon>
    ),
  },
  {
    to: '/departments',
    label: 'Departments',
    icon: (
      <Icon>
        <path d="M3 21h18M5 21V7l7-4 7 4v14M9 10h1M14 10h1M9 14h1M14 14h1" />
      </Icon>
    ),
  },
  {
    to: '/lookup-types',
    label: 'Lookup Management',
    icon: (
      <Icon>
        <path d="M4 6h16M4 12h16M4 18h16" />
        <circle cx="8" cy="6" r="2" />
        <circle cx="16" cy="12" r="2" />
        <circle cx="10" cy="18" r="2" />
      </Icon>
    ),
  },
]
export function AdminLayout() {
  const [collapsed, setCollapsed] = useState(false)
  const [mobileOpen, setMobileOpen] = useState(false)
  const location = useLocation()
  // Keep the current page's menu item visible when the menu is longer than the window.
  useEffect(() => {
    document.querySelectorAll('.sidebar-scroll a[aria-current="page"]').forEach((link) => link.scrollIntoView?.({ block: 'nearest' }))
  }, [location.pathname, mobileOpen])
  const user = useAuthStore((state) => state.currentUser)
  const logout = useAuthStore((state) => state.logout)
  const clearContext = useTenantContextStore((state) => state.clear)
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const navigation = navigationItems.filter((item) => {
    if (item.to === '/') return hasPermission(permissions.organizationsView)
    if (item.to === '/buildings') return hasPermission(permissions.buildingsView)
    if (item.to === '/units') return hasPermission(permissions.unitsView)
    if (item.to === '/residents') return hasPermission(permissions.residentsView)
    if (item.to === '/resident-reports') return hasPermission(permissions.residentReportsView)
    if (item.to === '/activity-log') return hasPermission(permissions.residentReportsView)
    if (item.to === '/gate') return hasPermission(permissions.gateEntryManage)
    if (item.to === '/gate-records') return hasPermission(permissions.gateLogsView)
    if (item.to === '/billing') return hasPermission(permissions.billingView) || hasPermission(permissions.billingManage)
    if (item.to === '/helpdesk')
      return hasPermission(permissions.helpdeskView) || hasPermission(permissions.helpdeskManage) || hasPermission(permissions.helpdeskWork)
    if (item.to === '/communities') return hasPermission(permissions.communitiesView)
    if (item.to === '/memberships') return hasPermission(permissions.organizationsView) && hasPermission(permissions.organizationsUpdate)
    if (item.to === '/organizations') return hasPermission(permissions.organizationsView)
    if (item.to === '/departments') return hasPermission(permissions.departmentsView)
    if (item.to === '/lookup-types') return hasPermission(permissions.lookupTypesView)
    return hasPermission(permissions.usersView)
  })
  const currentPage =
    (location.pathname.startsWith('/profile') ? 'My profile' : undefined) ??
    navigation.find((item) =>
      item.to === '/' ? location.pathname === '/' : location.pathname === item.to || location.pathname.startsWith(item.to + '/'),
    )?.label ??
    'Administration'
  const signOut = () => {
    clearContext()
    logout()
    toastBus.flash({ message: 'You have been signed out.', variant: 'success' })
    window.location.assign('/login')
  }
  const sidebar = (
    <aside
      className={`flex h-full max-h-dvh flex-col overflow-hidden bg-slate-950 text-slate-200 transition-all ${collapsed ? 'w-20' : 'w-72'}`}
    >
      <div className="flex h-20 shrink-0 items-center gap-3 border-b border-slate-800 px-5">
        <div className="grid h-12 w-12 shrink-0 place-items-center rounded-xl bg-white text-lg font-black text-indigo-700">D</div>
        {!collapsed && (
          <div className="min-w-0">
            <p className="font-bold tracking-wide text-white">DWAR</p>
            <p className="text-xs text-slate-400">{t('Administration')}</p>
          </div>
        )}
        <button
          type="button"
          aria-label={t('Toggle side menu')}
          onClick={() => setCollapsed((v) => !v)}
          className="ml-auto hidden rounded-lg p-2 text-slate-400 hover:bg-slate-800 hover:text-white lg:block"
        >
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" className={`h-4 w-4 ${collapsed ? 'rotate-180' : ''}`}>
            <path d="m15 18-6-6 6-6" />
          </svg>
        </button>
      </div>
      <nav className="sidebar-scroll min-h-0 flex-1 overflow-y-auto overscroll-contain px-3 py-4" aria-label={t('Administration menu')}>
        {!collapsed && <p className="mb-3 px-3 text-xs font-semibold uppercase tracking-widest text-slate-400">{t('Management')}</p>}
        <div className="space-y-1">
          {navigation.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              onClick={() => setMobileOpen(false)}
              title={collapsed ? t(item.label) : undefined}
              className={({ isActive }) =>
                `flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition ${isActive ? 'bg-blue-600 text-white shadow-lg shadow-blue-950/30' : 'text-slate-300 hover:bg-slate-900 hover:text-white'} ${collapsed ? 'justify-center' : ''}`
              }
            >
              {item.icon}
              {!collapsed && <span>{t(item.label)}</span>}
            </NavLink>
          ))}
        </div>
      </nav>
      <div className="shrink-0 border-t border-slate-800 p-4">
        <div className={`flex items-center ${collapsed ? 'justify-center' : 'gap-3'}`}>
          <div className="grid h-10 w-10 shrink-0 place-items-center rounded-full bg-indigo-100 font-bold text-indigo-700">
            {user?.email?.charAt(0).toUpperCase() ?? 'A'}
          </div>
          {!collapsed && (
            <div className="min-w-0">
              <Link
                to="/profile"
                onClick={() => setMobileOpen(false)}
                className="block truncate text-sm text-white hover:underline"
                title={t('My profile')}
              >
                {user?.email}
              </Link>
              <button type="button" onClick={signOut} className="text-xs text-slate-400 hover:text-white">
                {t('Sign out')}
              </button>
            </div>
          )}
        </div>
      </div>
    </aside>
  )
  return (
    <div className="min-h-screen bg-slate-100 text-slate-900">
      <div className="fixed inset-y-0 left-0 z-40 hidden lg:block">{sidebar}</div>
      {mobileOpen && (
        <>
          <button
            type="button"
            aria-label={t('Close side menu')}
            className="fixed inset-0 z-40 bg-slate-950/50 lg:hidden"
            onClick={() => setMobileOpen(false)}
          />
          <div className="fixed inset-y-0 left-0 z-50 lg:hidden">{sidebar}</div>
        </>
      )}
      <div className={`min-h-screen transition-all ${collapsed ? 'lg:pl-20' : 'lg:pl-72'}`}>
        <header className="sticky top-0 z-30 flex h-16 items-center justify-between border-b border-slate-200 bg-white px-4 shadow-sm sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              aria-label={t('Open side menu')}
              onClick={() => setMobileOpen(true)}
              className="rounded-lg border border-slate-200 p-2 lg:hidden"
            >
              ☰
            </button>
            <div>
              <p className="text-sm font-semibold">{t(currentPage)}</p>
              <p className="hidden text-xs text-slate-500 sm:block">{t('Dwar identity administration')}</p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            {hasPermission(permissions.organizationsView) && (
              <div className="hidden xl:block">
                <TenantContextSelector />
              </div>
            )}
            <Link
              to="/profile"
              className="hidden text-sm text-slate-500 hover:text-slate-900 hover:underline md:inline"
              title={t('My profile')}
            >
              {user?.email}
            </Link>
            <Button variant="secondary" className="lg:hidden" onClick={signOut}>
              {t('Sign out')}
            </Button>
          </div>
        </header>
        <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">
          {hasPermission(permissions.organizationsView) && (
            <div className="mb-5 xl:hidden">
              <TenantContextSelector />
            </div>
          )}
          <Outlet />
        </main>
      </div>
    </div>
  )
}
