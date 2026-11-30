import { api, clean } from './api'
import type { Leave, LeaveList, SaveLeaveRequest } from '@/models'

export const leavesService = {
  list: (q: { search?: string; leaveType?: number; status?: string; from?: string; to?: string }) =>
    api.get<LeaveList>('/leaves', { params: clean({ ...q }) }).then((r) => r.data),
  create: (b: SaveLeaveRequest) => api.post<Leave>('/leaves', b).then((r) => r.data),
  update: (id: number, b: SaveLeaveRequest) => api.put<Leave>(`/leaves/${id}`, b).then((r) => r.data),
  remove: (id: number) => api.delete(`/leaves/${id}`).then((r) => r.data),
}
