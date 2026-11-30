import { api } from './api'
import type { DashboardStats } from '@/models'

export const dashboardService = {
  stats: () => api.get<DashboardStats>('/dashboard/stats').then((r) => r.data),
}
