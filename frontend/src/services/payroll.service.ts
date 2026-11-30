import { api, clean } from './api'
import type { PayRequest, PayrollItemsResult, PayrollPreview, PayrollRun } from '@/models'

export const payrollService = {
  preview: (q: { periodType: number; from: string; to: string }) =>
    api.get<PayrollPreview>('/payroll/preview', { params: q }).then((r) => r.data),
  distribute: (b: {
    periodType: number
    periodStart: string
    periodEnd: string
    selectedEmployeeIds?: number[] | null
    notes?: string | null
  }) => api.post<PayrollRun>('/payroll/distribute', b).then((r) => r.data),
  runs: () => api.get<PayrollRun[]>('/payroll/runs').then((r) => r.data),
  items: (q: { runId?: number; take?: number }) =>
    api.get<PayrollItemsResult>('/payroll/items', { params: clean({ ...q }) }).then((r) => r.data),
  pay: (itemId: number, b: PayRequest) => api.post(`/payroll/items/${itemId}/pay`, b).then((r) => r.data),
}
