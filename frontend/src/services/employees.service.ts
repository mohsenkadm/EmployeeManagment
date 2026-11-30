import { api, clean } from './api'
import type { Employee, Paged, SaveEmployeeRequest } from '@/models'

export interface EmployeeQuery {
  search?: string
  isActive?: boolean
  page?: number
  pageSize?: number
}

export const employeesService = {
  list: (q: EmployeeQuery) =>
    api.get<Paged<Employee>>('/employees', { params: clean({ ...q }) }).then((r) => r.data),
  get: (id: number) => api.get<Employee>(`/employees/${id}`).then((r) => r.data),
  create: (b: SaveEmployeeRequest) => api.post<Employee>('/employees', b).then((r) => r.data),
  update: (id: number, b: SaveEmployeeRequest) =>
    api.put<Employee>(`/employees/${id}`, b).then((r) => r.data),
  remove: (id: number) => api.delete(`/employees/${id}`).then((r) => r.data),
}
