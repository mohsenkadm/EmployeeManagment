import { api } from './api'
import type { AdminInfo, LoginResponse } from '@/models'

export const authService = {
  login: (username: string, password: string) =>
    api.post<LoginResponse>('/auth/login', { username, password }).then((r) => r.data),
  me: () => api.get<AdminInfo>('/auth/me').then((r) => r.data),
}
