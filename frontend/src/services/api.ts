import axios from 'axios'

export const TOKEN_KEY = 'auth_token'
export const ADMIN_KEY = 'auth_admin'
export const UNAUTHORIZED_EVENT = 'auth:unauthorized'

const base = import.meta.env.VITE_API_URL as string | undefined

export const api = axios.create({
  // Prefer VITE_API_URL when set (production). Otherwise use relative /api (Vite proxy in local dev).
  baseURL: base ? `${base.replace(/\/$/, '')}/api` : '/api',
  headers: { 'Content-Type': 'application/json' },
})

api.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

api.interceptors.response.use(
  (r) => r,
  (error) => {
    const status = error?.response?.status
    const url: string = error?.config?.url ?? ''
    if (status === 401 && !url.includes('/auth/login')) {
      localStorage.removeItem(TOKEN_KEY)
      localStorage.removeItem(ADMIN_KEY)
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
    }
    return Promise.reject(error)
  },
)

/** Remove undefined / empty-string params so the query string stays clean. */
export function clean<T extends Record<string, unknown>>(params: T) {
  const out: Record<string, unknown> = {}
  for (const [k, v] of Object.entries(params)) {
    if (v === undefined || v === null || v === '') continue
    out[k] = v
  }
  return out
}
