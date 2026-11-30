import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Button, Card, EmptyState, Field, Input, Modal, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th, Badge } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { LeaveType, P, leaveTypeLabels, type SaveLeaveRequest } from '@/models'
import { employeesService, leavesService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { formatDate, formatNumber, toDateInput } from '@/utils/format'

export default function LeavesPage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [search, setSearch] = useState('')
  const [open, setOpen] = useState(false)
  const [form, setForm] = useState<SaveLeaveRequest>({
    employeeId: 0,
    leaveType: LeaveType.Annual,
    startDate: toDateInput(),
    endDate: toDateInput(),
    isApproved: true,
    reason: '',
  })

  const list = useQuery({
    queryKey: ['leaves', search],
    queryFn: () => leavesService.list({ search: search || undefined }),
  })
  const employees = useQuery({
    queryKey: ['employees-mini'],
    queryFn: () => employeesService.list({ isActive: true, page: 1, pageSize: 500 }),
    enabled: open,
  })

  const saveMut = useMutation({
    mutationFn: () => leavesService.create(form),
    onSuccess: () => {
      toast.success('تمت إضافة الإجازة')
      setOpen(false)
      qc.invalidateQueries({ queryKey: ['leaves'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const deleteMut = useMutation({
    mutationFn: (id: number) => leavesService.remove(id),
    onSuccess: () => {
      toast.success('تم حذف الإجازة')
      qc.invalidateQueries({ queryKey: ['leaves'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  return (
    <div>
      <PageHeader
        title="الإجازات"
        actions={
          has(P.ManageLeaves) ? (
            <Button onClick={() => setOpen(true)}>إضافة إجازة</Button>
          ) : null
        }
      />
      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="الإجمالي" value={formatNumber(list.data?.stats.total)} />
        <StatCard label="معتمدة" value={formatNumber(list.data?.stats.approved)} accent="success" />
        <StatCard label="بانتظار" value={formatNumber(list.data?.stats.pending)} accent="warning" />
        <StatCard label="أيام هذا الشهر" value={formatNumber(list.data?.stats.daysThisMonth)} accent="brand" />
      </div>
      <Card className="mb-4">
        <Field label="بحث">
          <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="الموظف / السبب" />
        </Field>
      </Card>
      {list.isLoading ? (
        <Skeleton className="h-64" />
      ) : !list.data?.items.length ? (
        <EmptyState title="لا توجد إجازات" />
      ) : (
        <TableShell>
          <thead>
            <tr>
              <Th>الموظف</Th>
              <Th>النوع</Th>
              <Th>من</Th>
              <Th>إلى</Th>
              <Th>الأيام</Th>
              <Th>الحالة</Th>
              <Th>السبب</Th>
              <Th></Th>
            </tr>
          </thead>
          <tbody>
            {list.data.items.map((l) => (
              <tr key={l.leaveId}>
                <Td>{l.employeeName}</Td>
                <Td>{l.leaveTypeText || leaveTypeLabels[l.leaveType]}</Td>
                <Td>{formatDate(l.startDate)}</Td>
                <Td>{formatDate(l.endDate)}</Td>
                <Td>{l.totalDays}</Td>
                <Td>
                  <Badge tone={l.isApproved ? 'success' : 'warning'}>{l.statusText}</Badge>
                </Td>
                <Td>{l.reason || '—'}</Td>
                <Td>
                  {has(P.ManageLeaves) && (
                    <Button
                      variant="danger"
                      className="!px-2 !py-1"
                      onClick={() => {
                        if (confirm('حذف الإجازة؟')) deleteMut.mutate(l.leaveId)
                      }}
                    >
                      حذف
                    </Button>
                  )}
                </Td>
              </tr>
            ))}
          </tbody>
        </TableShell>
      )}

      <Modal open={open} title="إضافة إجازة" onClose={() => setOpen(false)}>
        <div className="grid gap-3">
          <Field label="الموظف">
            <Select
              value={form.employeeId}
              onChange={(e) => setForm({ ...form, employeeId: Number(e.target.value) })}
            >
              <option value={0}>اختر...</option>
              {(employees.data?.items ?? []).map((e) => (
                <option key={e.employeeId} value={e.employeeId}>
                  {e.name}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="النوع">
            <Select value={form.leaveType} onChange={(e) => setForm({ ...form, leaveType: Number(e.target.value) })}>
              <option value={1}>سنوية</option>
              <option value={0}>مرضية</option>
              <option value={2}>طارئة</option>
              <option value={3}>بدون راتب</option>
            </Select>
          </Field>
          <div className="grid grid-cols-2 gap-3">
            <Field label="من">
              <Input type="date" value={form.startDate} onChange={(e) => setForm({ ...form, startDate: e.target.value })} />
            </Field>
            <Field label="إلى">
              <Input type="date" value={form.endDate} onChange={(e) => setForm({ ...form, endDate: e.target.value })} />
            </Field>
          </div>
          <Field label="السبب">
            <Input value={form.reason ?? ''} onChange={(e) => setForm({ ...form, reason: e.target.value })} />
          </Field>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={form.isApproved} onChange={(e) => setForm({ ...form, isApproved: e.target.checked })} />
            معتمدة
          </label>
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setOpen(false)}>إلغاء</Button>
            <Button loading={saveMut.isPending} onClick={() => saveMut.mutate()}>حفظ</Button>
          </div>
        </div>
      </Modal>
    </div>
  )
}
