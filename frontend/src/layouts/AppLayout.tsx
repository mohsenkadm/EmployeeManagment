import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import {
  CalendarDays,
  ChevronRight,
  ClipboardList,
  Coins,
  Gift,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  Settings,
  Shield,
  Sun,
  Users,
  Wallet,
  FileSpreadsheet,
  Clock3,
} from 'lucide-react'
import { useState } from 'react'
import { useAuth } from '@/context/AuthContext'
import { useTheme } from '@/context/ThemeContext'
import { P } from '@/models'
import { cn } from '@/utils/cn'
import { initials } from '@/utils/format'

const nav = [
  {
    group: 'الرئيسية',
    items: [{ to: '/', label: 'لوحة التحكم', icon: LayoutDashboard, perm: null as string | null }],
  },
  {
    group: 'الموارد البشرية',
    items: [
      { to: '/employees', label: 'الموظفون', icon: Users, perm: P.ViewEmployees },
      { to: '/attendance', label: 'الحضور والغياب', icon: Clock3, perm: P.ViewAttendance },
      { to: '/leaves', label: 'الإجازات', icon: CalendarDays, perm: P.ViewLeaves },
    ],
  },
  {
    group: 'المالية',
    items: [
      { to: '/payroll', label: 'الرواتب', icon: Wallet, perm: P.ViewPayroll },
      { to: '/loans', label: 'القروض والأقساط', icon: Coins, perm: P.ViewLoans },
      { to: '/rewards', label: 'النقاط والمكافآت', icon: Gift, perm: P.ViewRewards },
    ],
  },
  {
    group: 'النظام',
    items: [
      { to: '/reports', label: 'التقارير', icon: FileSpreadsheet, perm: P.ViewReports },
      { to: '/settings', label: 'الإعدادات', icon: Settings, perm: P.ManageSettings },
      { to: '/admins', label: 'المديرين والصلاحيات', icon: Shield, perm: P.ManageAdmins },
    ],
  },
]

export default function AppLayout() {
  const { admin, logout, has } = useAuth()
  const { theme, toggle } = useTheme()
  const navigate = useNavigate()
  const [collapsed, setCollapsed] = useState(false)

  return (
    <div className="flex min-h-screen bg-[var(--bg)]">
      <aside
        className={cn(
          'sticky top-0 flex h-screen flex-col border-l border-black/10 bg-[var(--sidebar)] text-[var(--sidebar-text)] transition-all duration-300',
          collapsed ? 'w-[76px]' : 'w-[280px]',
        )}
      >
        <div className="flex items-center gap-3 border-b border-white/10 px-4 py-4">
          <button
            type="button"
            onClick={() => setCollapsed((v) => !v)}
            className="rounded-xl bg-white/10 p-2 hover:bg-white/15"
            aria-label="طي القائمة"
          >
            {collapsed ? <ChevronRight size={18} /> : <Menu size={18} />}
          </button>
          {!collapsed && (
            <div>
              <div className="text-sm font-extrabold tracking-wide">برنامج حامد</div>
              <div className="text-xs text-[var(--sidebar-muted)]">إدارة الموظفين</div>
            </div>
          )}
        </div>

        <div className="border-b border-white/10 px-3 py-4">
          <div className="flex items-center gap-3 rounded-2xl bg-white/5 p-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-full bg-[var(--sidebar-active)] text-sm font-bold text-slate-950">
              {initials(admin?.fullName || admin?.username || 'م')}
            </div>
            {!collapsed && (
              <div className="min-w-0">
                <div className="truncate text-sm font-bold">{admin?.fullName || admin?.username}</div>
                <div className="text-xs text-[var(--sidebar-muted)]">مدير النظام</div>
              </div>
            )}
          </div>
        </div>

        <nav className="flex-1 overflow-y-auto px-2 py-3">
          {nav.map((section) => {
            const items = section.items.filter((i) => !i.perm || has(i.perm as never))
            if (!items.length) return null
            return (
              <div key={section.group} className="mb-4">
                {!collapsed && (
                  <div className="mb-2 px-3 text-[11px] font-bold tracking-wider text-[var(--sidebar-muted)]">
                    {section.group}
                  </div>
                )}
                <div className="space-y-1">
                  {items.map((item) => {
                    const Icon = item.icon
                    return (
                      <NavLink
                        key={item.to}
                        to={item.to}
                        end={item.to === '/'}
                        title={collapsed ? item.label : undefined}
                        className={({ isActive }) =>
                          cn(
                            'flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-semibold transition',
                            isActive
                              ? 'bg-[var(--sidebar-active)] text-slate-950'
                              : 'text-[var(--sidebar-text)] hover:bg-white/10',
                          )
                        }
                      >
                        <Icon size={18} className="shrink-0" />
                        {!collapsed && <span>{item.label}</span>}
                      </NavLink>
                    )
                  })}
                </div>
              </div>
            )
          })}
        </nav>

        <div className="space-y-2 border-t border-white/10 p-3">
          <button
            type="button"
            onClick={toggle}
            className="flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-semibold hover:bg-white/10"
          >
            {theme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}
            {!collapsed && <span>{theme === 'dark' ? 'الوضع النهاري' : 'الوضع الليلي'}</span>}
          </button>
          <button
            type="button"
            onClick={() => {
              logout()
              navigate('/login', { replace: true })
            }}
            className="flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-semibold text-rose-200 hover:bg-rose-500/20"
          >
            <LogOut size={18} />
            {!collapsed && <span>خروج</span>}
          </button>
        </div>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="sticky top-0 z-20 flex items-center justify-between gap-3 border-b border-[var(--border)] bg-[color-mix(in_srgb,var(--bg-elevated)_88%,transparent)] px-4 py-3 backdrop-blur md:px-6">
          <div className="flex items-center gap-2 text-[var(--text-muted)]">
            <ClipboardList size={18} className="text-brand-600" />
            <span className="text-sm font-semibold">برنامج حامد — نظام إدارة الموظفين والحضور والرواتب</span>
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={toggle}
              className="rounded-xl border border-[var(--border)] bg-[var(--bg-elevated)] p-2 hover:bg-[var(--bg-muted)]"
            >
              {theme === 'dark' ? <Sun size={16} /> : <Moon size={16} />}
            </button>
            <div className="hidden rounded-xl border border-[var(--border)] bg-[var(--bg-elevated)] px-3 py-1.5 text-sm font-semibold sm:block">
              {admin?.fullName || admin?.username}
            </div>
          </div>
        </header>
        <main className="flex-1 p-4 md:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
