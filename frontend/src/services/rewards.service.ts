import { api, clean } from './api'
import type { PayRequest, PointLedgerResult, PointType, RewardPayoutList } from '@/models'

export const pointsService = {
  ledger: (q: { year?: number; search?: string }) =>
    api.get<PointLedgerResult>('/points', { params: clean({ ...q }) }).then((r) => r.data),
  types: () => api.get<PointType[]>('/points/types').then((r) => r.data),
  add: (b: { employeeId: number; pointTypeId: number; points: number; reason?: string | null }) =>
    api.post('/points', b).then((r) => r.data),
  migrateLegacy: () => api.post('/points/migrate-legacy').then((r) => r.data),
}

export const rewardsService = {
  list: (year: number) => api.get<RewardPayoutList>('/rewards', { params: { year } }).then((r) => r.data),
  calculate: (b: { employeeId: number; year: number; forceRecalculate: boolean }) =>
    api.post('/rewards/calculate', b).then((r) => r.data),
  calculateAll: (year: number) =>
    api.post<{ year: number; created: number }>('/rewards/calculate-all', { year }).then((r) => r.data),
  approve: (id: number) => api.post(`/rewards/${id}/approve`).then((r) => r.data),
  pay: (id: number, b: PayRequest) => api.post(`/rewards/${id}/pay`, b).then((r) => r.data),
}
