import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { lazy, Suspense } from 'react'
import { BrowserRouter, Navigate, Outlet, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from '@/context/AuthContext'
import { ThemeProvider } from '@/context/ThemeContext'
import { ToastProvider } from '@/context/ToastContext'
import AppLayout from '@/layouts/AppLayout'
import { Skeleton } from '@/components/ui'
import { P } from '@/models'

const LoginPage = lazy(() => import('@/pages/LoginPage'))
const DashboardPage = lazy(() => import('@/pages/DashboardPage'))
const EmployeesPage = lazy(() => import('@/pages/EmployeesPage'))
const AttendancePage = lazy(() => import('@/pages/AttendancePage'))
const LeavesPage = lazy(() => import('@/pages/LeavesPage'))
const PayrollPage = lazy(() => import('@/pages/PayrollPage'))
const LoansPage = lazy(() => import('@/pages/LoansPage'))
const RewardsPage = lazy(() => import('@/pages/RewardsPage'))
const ReportsPage = lazy(() => import('@/pages/ReportsPage'))
const SettingsPage = lazy(() => import('@/pages/SettingsPage'))
const AdminsPage = lazy(() => import('@/pages/AdminsPage'))

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: false,
      retry: 1,
    },
  },
})

function PageFallback() {
  return (
    <div className="space-y-4">
      <Skeleton className="h-10 w-64" />
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {Array.from({ length: 4 }).map((_, i) => (
          <Skeleton key={i} className="h-28" />
        ))}
      </div>
      <Skeleton className="h-80" />
    </div>
  )
}

function Protected() {
  const { token, loading } = useAuth()
  if (loading) {
    return (
      <div className="flex min-h-screen items-center justify-center">
        <Skeleton className="h-12 w-48" />
      </div>
    )
  }
  if (!token) return <Navigate to="/login" replace />
  return <Outlet />
}

function PermRoute({ permission, children }: { permission: string; children: React.ReactNode }) {
  const { has } = useAuth()
  if (!has(permission as never)) return <Navigate to="/" replace />
  return <>{children}</>
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider>
        <ToastProvider>
          <AuthProvider>
            <BrowserRouter>
              <Suspense fallback={<PageFallback />}>
                <Routes>
                  <Route path="/login" element={<LoginPage />} />
                  <Route element={<Protected />}>
                    <Route element={<AppLayout />}>
                      <Route index element={<DashboardPage />} />
                      <Route
                        path="employees"
                        element={
                          <PermRoute permission={P.ViewEmployees}>
                            <EmployeesPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="attendance"
                        element={
                          <PermRoute permission={P.ViewAttendance}>
                            <AttendancePage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="leaves"
                        element={
                          <PermRoute permission={P.ViewLeaves}>
                            <LeavesPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="payroll"
                        element={
                          <PermRoute permission={P.ViewPayroll}>
                            <PayrollPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="loans"
                        element={
                          <PermRoute permission={P.ViewLoans}>
                            <LoansPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="rewards"
                        element={
                          <PermRoute permission={P.ViewRewards}>
                            <RewardsPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="reports"
                        element={
                          <PermRoute permission={P.ViewReports}>
                            <ReportsPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="settings"
                        element={
                          <PermRoute permission={P.ManageSettings}>
                            <SettingsPage />
                          </PermRoute>
                        }
                      />
                      <Route
                        path="admins"
                        element={
                          <PermRoute permission={P.ManageAdmins}>
                            <AdminsPage />
                          </PermRoute>
                        }
                      />
                    </Route>
                  </Route>
                  <Route path="*" element={<Navigate to="/" replace />} />
                </Routes>
              </Suspense>
            </BrowserRouter>
          </AuthProvider>
        </ToastProvider>
      </ThemeProvider>
    </QueryClientProvider>
  )
}
