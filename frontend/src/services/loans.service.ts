import { api, clean } from './api'
import type { CreateLoanRequest, InstallmentPage, LoanList, PayRequest, Loan } from '@/models'

export const loansService = {
  list: (q: { search?: string; type?: string }) =>
    api.get<LoanList>('/loans', { params: clean({ ...q }) }).then((r) => r.data),
  installments: (q: { search?: string; type?: string; status?: string; page?: number; pageSize?: number }) =>
    api.get<InstallmentPage>('/loans/installments', { params: clean({ ...q }) }).then((r) => r.data),
  create: (b: CreateLoanRequest) => api.post<Loan>('/loans', b).then((r) => r.data),
  updateNotes: (id: number, notes: string | null) => api.put<Loan>(`/loans/${id}`, { notes }).then((r) => r.data),
  remove: (id: number) => api.delete(`/loans/${id}`).then((r) => r.data),
  payInstallment: (id: number, b: PayRequest) =>
    api.post(`/loans/installments/${id}/pay`, b).then((r) => r.data),
}
