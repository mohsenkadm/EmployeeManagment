import { api, clean } from './api'
import type {
  AttendanceRecord,
  BulkPunchRequest,
  BulkResult,
  DailyRoster,
  Paged,
  SaveAttendanceRequest,
} from '@/models'

export const attendanceService = {
  roster: (q: { date: string; activeOnly?: boolean; search?: string; status?: string }) =>
    api.get<DailyRoster>('/attendance/roster', { params: clean({ ...q }) }).then((r) => r.data),
  history: (q: {
    from?: string
    to?: string
    search?: string
    status?: string
    page?: number
    pageSize?: number
  }) => api.get<Paged<AttendanceRecord>>('/attendance', { params: clean({ ...q }) }).then((r) => r.data),
  get: (id: number) => api.get<AttendanceRecord>(`/attendance/${id}`).then((r) => r.data),
  create: (b: SaveAttendanceRequest) => api.post<AttendanceRecord>('/attendance', b).then((r) => r.data),
  update: (id: number, b: SaveAttendanceRequest) =>
    api.put<AttendanceRecord>(`/attendance/${id}`, b).then((r) => r.data),
  remove: (id: number) => api.delete(`/attendance/${id}`).then((r) => r.data),
  bulkPunch: (b: BulkPunchRequest) => api.post<BulkResult>('/attendance/bulk-punch', b).then((r) => r.data),
}
