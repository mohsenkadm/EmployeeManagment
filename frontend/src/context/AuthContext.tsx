import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import type { AdminInfo, Permission } from '@/models'
import { ADMIN_KEY, TOKEN_KEY, UNAUTHORIZED_EVENT, authService } from '@/services'

interface AuthState {
  token: string | null
  admin: AdminInfo | null
  loading: boolean
  login: (username: string, password: string) => Promise<void>
  logout: () => void
  has: (...perms: Permission[]) => boolean
  hasAny: (...perms: Permission[]) => boolean
}

const AuthContext = createContext<AuthState | null>(null)

function readStoredAdmin(): AdminInfo | null {
  try {
    const raw = localStorage.getItem(ADMIN_KEY)
    return raw ? (JSON.parse(raw) as AdminInfo) : null
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem(TOKEN_KEY))
  const [admin, setAdmin] = useState<AdminInfo | null>(() => readStoredAdmin())
  const [loading, setLoading] = useState(!!localStorage.getItem(TOKEN_KEY))

  const logout = useCallback(() => {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(ADMIN_KEY)
    setToken(null)
    setAdmin(null)
  }, [])

  const login = useCallback(async (username: string, password: string) => {
    const res = await authService.login(username, password)
    if (!res.token) throw new Error('لم يتم استلام رمز الدخول.')
    localStorage.setItem(TOKEN_KEY, res.token)
    localStorage.setItem(ADMIN_KEY, JSON.stringify(res.admin))
    setToken(res.token)
    setAdmin(res.admin)
  }, [])

  useEffect(() => {
    const onUnauthorized = () => logout()
    window.addEventListener(UNAUTHORIZED_EVENT, onUnauthorized)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, onUnauthorized)
  }, [logout])

  useEffect(() => {
    if (!token) {
      setLoading(false)
      return
    }
    let cancelled = false
    setLoading(true)
    authService
      .me()
      .then((me) => {
        if (cancelled) return
        setAdmin(me)
        localStorage.setItem(ADMIN_KEY, JSON.stringify(me))
      })
      .catch(() => {
        if (!cancelled) logout()
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [token, logout])

  const has = useCallback(
    (...perms: Permission[]) => {
      if (!admin) return false
      return perms.every((p) => admin.permissions.includes(p))
    },
    [admin],
  )

  const hasAny = useCallback(
    (...perms: Permission[]) => {
      if (!admin) return false
      return perms.some((p) => admin.permissions.includes(p))
    },
    [admin],
  )

  const value = useMemo(
    () => ({ token, admin, loading, login, logout, has, hasAny }),
    [token, admin, loading, login, logout, has, hasAny],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
