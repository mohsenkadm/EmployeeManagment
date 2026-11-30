import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge, Button, EmptyState, Field, Input, Modal, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { LoanType, P, installmentStatusLabels, loanTypeLabels, type CreateLoanRequest } from '@/models'
import { employeesService, loansService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { addDays, formatDate, formatMoney, formatNumber, toDateInput } from '@/utils/format'

export default function LoansPage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [tab, setTab] = useState<'loans' | 'installments'>('loans')
  const [page, setPage] = useState(1)
  const [open, setOpen] = useState(false)
  const [payOpen, setPayOpen] = useState<{ id: number; remaining: number } | null>(null)
  const [amount, setAmount] = useState(0)
  const [form, setForm] = useState<CreateLoanRequest>({
    employeeId: 0,
    amount: 0,
    loanType: LoanType.Weekly,
    installmentCount: 4,
    firstDueDate: toDateInput(addDays(new Date(), 7)),
    notes: '',
  })

  const loans = useQuery({ queryKey: ['loans'], queryFn: () => loansService.list({}) })
  const installments = useQuery({
    queryKey: ['installments', page],
    queryFn: () => loansService.installments({ page, pageSize: 25 }),
  })
  const employees = useQuery({
    queryKey: ['employees-mini'],
    queryFn: () => employeesService.list({ isActive: true, page: 1, pageSize: 500 }),
    enabled: open,
  })

  const createMut = useMutation({
    mutationFn: () => loansService.create(form),
    onSuccess: () => {
      toast.success('تم إنشاء القرض')
      setOpen(false)
      qc.invalidateQueries({ queryKey: ['loans'] })
      qc.invalidateQueries({ queryKey: ['installments'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const payMut = useMutation({
    mutationFn: () => loansService.payInstallment(payOpen!.id, { amount }),
    onSuccess: () => {
      toast.success('تم تسديد القسط')
      setPayOpen(null)
      qc.invalidateQueries({ queryKey: ['loans'] })
      qc.invalidateQueries({ queryKey: ['installments'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  return (
    <div>
      <PageHeader
        title="القروض والأقساط"
        actions={has(P.AddLoan) ? <Button onClick={() => setOpen(true)}>إضافة قرض</Button> : null}
      />
      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="إجمالي القروض" value={formatMoney(loans.data?.totalAmount)} />
        <StatCard label="أقساط مستحقة" value={formatNumber(installments.data?.dueCount)} accent="warning" />
        <StatCard label="أقساط متأخرة" value={formatNumber(installments.data?.overdueCount)} accent="danger" />
        <StatCard label="متبقي الأقساط" value={formatMoney(installments.data?.remainingAmount)} accent="brand" />
      </div>

      <div className="mb-4 flex gap-2">
        <Button variant={tab === 'loans' ? 'primary' : 'secondary'} onClick={() => setTab('loans')}>القروض</Button>
        <Button variant={tab === 'installments' ? 'primary' : 'secondary'} onClick={() => setTab('installments')}>متابعة الأقساط</Button>
      </div>

      {tab === 'loans' ? (
        loans.isLoading ? <Skeleton className="h-64" /> : !loans.data?.items.length ? <EmptyState title="لا توجد قروض" /> : (
          <TableShell>
            <thead><tr><Th>الموظف</Th><Th>المبلغ</Th><Th>النوع</Th><Th>أقساط</Th><Th>المدفوع</Th><Th>المتبقي</Th></tr></thead>
            <tbody>
              {loans.data.items.map((l) => (
                <tr key={l.loanId}>
                  <Td>{l.employeeName}</Td>
                  <Td>{formatMoney(l.amount)}</Td>
                  <Td>{l.loanTypeText || loanTypeLabels[l.loanType]}</Td>
                  <Td>{l.installmentCount}</Td>
                  <Td>{formatMoney(l.paidAmount)}</Td>
                  <Td>{formatMoney(l.remaining)}</Td>
                </tr>
              ))}
            </tbody>
          </TableShell>
        )
      ) : installments.isLoading ? <Skeleton className="h-64" /> : (
        <>
          <TableShell>
            <thead><tr><Th>الموظف</Th><Th>الاستحقاق</Th><Th>المطلوب</Th><Th>المدفوع</Th><Th>المتبقي</Th><Th>الحالة</Th><Th></Th></tr></thead>
            <tbody>
              {(installments.data?.items ?? []).map((i) => (
                <tr key={i.installmentId}>
                  <Td>{i.employeeName}</Td>
                  <Td>{formatDate(i.dueDate)}</Td>
                  <Td>{formatMoney(i.amountDue)}</Td>
                  <Td>{formatMoney(i.amountPaid)}</Td>
                  <Td>{formatMoney(i.remaining)}</Td>
                  <Td><Badge tone={i.status === 3 ? 'danger' : i.status === 2 ? 'success' : 'warning'}>{installmentStatusLabels[i.status]}</Badge></Td>
                  <Td>
                    {has(P.PayInstallment) && i.remaining > 0 && (
                      <Button className="!px-2 !py-1" onClick={() => { setPayOpen({ id: i.installmentId, remaining: i.remaining }); setAmount(i.remaining) }}>تسديد</Button>
                    )}
                  </Td>
                </tr>
              ))}
            </tbody>
          </TableShell>
          <div className="mt-3 flex justify-end gap-2">
            <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>السابق</Button>
            <Button variant="secondary" disabled={page >= (installments.data?.totalPages || 1)} onClick={() => setPage((p) => p + 1)}>التالي</Button>
          </div>
        </>
      )}

      <Modal open={open} title="إضافة قرض" onClose={() => setOpen(false)}>
        <div className="grid gap-3">
          <Field label="الموظف">
            <Select value={form.employeeId} onChange={(e) => setForm({ ...form, employeeId: Number(e.target.value) })}>
              <option value={0}>اختر...</option>
              {(employees.data?.items ?? []).map((e) => <option key={e.employeeId} value={e.employeeId}>{e.name}</option>)}
            </Select>
          </Field>
          <Field label="المبلغ"><Input type="number" value={form.amount} onChange={(e) => setForm({ ...form, amount: Number(e.target.value) })} /></Field>
          <Field label="نوع التقسيط">
            <Select value={form.loanType} onChange={(e) => setForm({ ...form, loanType: Number(e.target.value) })}>
              <option value={0}>أسبوعي</option>
              <option value={2}>شهري</option>
            </Select>
          </Field>
          <Field label="عدد الأقساط"><Input type="number" value={form.installmentCount} onChange={(e) => setForm({ ...form, installmentCount: Number(e.target.value) })} /></Field>
          <Field label="أول استحقاق"><Input type="date" value={form.firstDueDate ?? ''} onChange={(e) => setForm({ ...form, firstDueDate: e.target.value })} /></Field>
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setOpen(false)}>إلغاء</Button>
            <Button loading={createMut.isPending} onClick={() => createMut.mutate()}>حفظ</Button>
          </div>
        </div>
      </Modal>

      <Modal open={!!payOpen} title="تسديد قسط" onClose={() => setPayOpen(null)}>
        <Field label={`المبلغ (المتبقي ${formatMoney(payOpen?.remaining)})`}>
          <Input type="number" value={amount} onChange={(e) => setAmount(Number(e.target.value))} />
        </Field>
        <div className="mt-4 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setPayOpen(null)}>إلغاء</Button>
          <Button loading={payMut.isPending} onClick={() => payMut.mutate()}>تأكيد</Button>
        </div>
      </Modal>
    </div>
  )
}
