import { api } from './api'
import type { AdminFlags, AdminUser } from '@/models'

export const adminsService = {
  list: () => api.get<AdminUser[]>('/admins').then((r) => r.data),
  create: (b: { username: string; password: string; fullName: string; isActive: boolean; flags: AdminFlags }) =>
    api.post<AdminUser>('/admins', b).then((r) => r.data),
  update: (id: number, b: { password?: string; fullName: string; isActive: boolean; flags: AdminFlags }) =>
    api.put<AdminUser>(`/admins/${id}`, b).then((r) => r.data),
  remove: (id: number) => api.delete(`/admins/${id}`).then((r) => r.data),
}
