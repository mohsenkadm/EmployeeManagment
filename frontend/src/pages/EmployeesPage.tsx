import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useMemo, useState } from 'react'
import { Plus, Pencil, Trash2 } from 'lucide-react'
import {
  Badge,
  Button,
  Card,
  EmptyState,
  Field,
  Input,
  Modal,
  PageHeader,
  Select,
  Skeleton,
  StatCard,
  TableShell,
  Td,
  Th,
} from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { P, SalaryType, salaryTypeLabels, type Employee, type SaveEmployeeRequest } from '@/models'
import { employeesService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { formatDate, formatMoney, formatNumber } from '@/utils/format'

const emptyForm = (): SaveEmployeeRequest => ({
  name: '',
  phoneNumber: '',
  salary: 0,
  salaryType: SalaryType.Weekly,
  lateDeductionAmount: 5000,
  overtimeHourAmount: 5000,
  workAddress: '',
  isActive: true,
})

export default function EmployeesPage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<'all' | 'true' | 'false'>('all')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(25)
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<Employee | null>(null)
  const [form, setForm] = useState<SaveEmployeeRequest>(emptyForm())

  const query = useQuery({
    queryKey: ['employees', search, status, page, pageSize],
    queryFn: () =>
      employeesService.list({
        search: search || undefined,
        isActive: status === 'all' ? undefined : status === 'true',
        page,
        pageSize,
      }),
  })

  const stats = useMemo(() => {
    const items = query.data?.items ?? []
    const total = query.data?.totalCount ?? 0
    const active = items.filter((e) => e.isActive).length
    const inactive = items.filter((e) => !e.isActive).length
    const now = new Date()
    const newcomers = items.filter((e) => {
      const d = new Date(e.createdDate)
      return d.getMonth() === now.getMonth() && d.getFullYear() === now.getFullYear()
    }).length
    return { total, active, inactive, newcomers }
  }, [query.data])

  const saveMut = useMutation({
    mutationFn: async () => {
      if (editing) return employeesService.update(editing.employeeId, form)
      return employeesService.create(form)
    },
    onSuccess: () => {
      toast.success(editing ? 'تم تعديل الموظف' : 'تمت إضافة الموظف')
      setOpen(false)
      setEditing(null)
      qc.invalidateQueries({ queryKey: ['employees'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const deleteMut = useMutation({
    mutationFn: (id: number) => employeesService.remove(id),
    onSuccess: () => {
      toast.success('تم حذف الموظف')
      qc.invalidateQueries({ queryKey: ['employees'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  function openCreate() {
    setEditing(null)
    setForm(emptyForm())
    setOpen(true)
  }

  function openEdit(emp: Employee) {
    setEditing(emp)
    setForm({
      name: emp.name,
      phoneNumber: emp.phoneNumber,
      salary: emp.salary,
      salaryType: emp.salaryType,
      lateDeductionAmount: emp.lateDeductionAmount,
      overtimeHourAmount: emp.overtimeHourAmount,
      workAddress: emp.workAddress,
      isActive: emp.isActive,
    })
    setOpen(true)
  }

  return (
    <div>
      <PageHeader
        title="إدارة الموظفين"
        subtitle="إضافة وتعديل وبحث مع ترقيم الصفحات"
        actions={
          has(P.AddEmployee) ? (
            <Button onClick={openCreate}>
              <Plus size={16} /> إضافة موظف
            </Button>
          ) : null
        }
      />

      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="الإجمالي" value={formatNumber(stats.total)} accent="brand" />
        <StatCard label="النشطون (الصفحة)" value={formatNumber(stats.active)} accent="success" />
        <StatCard label="غير النشطين (الصفحة)" value={formatNumber(stats.inactive)} accent="slate" />
        <StatCard label="جدد هذا الشهر (الصفحة)" value={formatNumber(stats.newcomers)} accent="warning" />
      </div>

      <Card className="mb-4">
        <div className="grid gap-3 md:grid-cols-4">
          <Field label="بحث">
            <Input
              placeholder="الاسم / الهاتف / العنوان"
              value={search}
              onChange={(e) => {
                setPage(1)
                setSearch(e.target.value)
              }}
            />
          </Field>
          <Field label="الحالة">
            <Select
              value={status}
              onChange={(e) => {
                setPage(1)
                setStatus(e.target.value as typeof status)
              }}
            >
              <option value="all">الكل</option>
              <option value="true">نشط</option>
              <option value="false">غير نشط</option>
            </Select>
          </Field>
          <Field label="حجم الصفحة">
            <Select
              value={pageSize}
              onChange={(e) => {
                setPage(1)
                setPageSize(Number(e.target.value))
              }}
            >
              {[10, 25, 50, 100].map((n) => (
                <option key={n} value={n}>
                  {n}
                </option>
              ))}
            </Select>
          </Field>
        </div>
      </Card>

      {query.isLoading ? (
        <Skeleton className="h-72" />
      ) : !query.data?.items.length ? (
        <EmptyState title="لا يوجد موظفون" hint="جرّب تعديل البحث أو أضف موظفاً جديداً" />
      ) : (
        <>
          <TableShell>
            <thead>
              <tr>
                <Th>#</Th>
                <Th>الاسم</Th>
                <Th>الهاتف</Th>
                <Th>الراتب</Th>
                <Th>النوع</Th>
                <Th>الحالة</Th>
                <Th>تاريخ الإضافة</Th>
                <Th>إجراءات</Th>
              </tr>
            </thead>
            <tbody>
              {query.data.items.map((e) => (
                <tr key={e.employeeId} className="hover:bg-[var(--bg-muted)]/50">
                  <Td>{e.employeeId}</Td>
                  <Td className="font-semibold">{e.name}</Td>
                  <Td>{e.phoneNumber || '—'}</Td>
                  <Td>{formatMoney(e.salary)}</Td>
                  <Td>{salaryTypeLabels[e.salaryType]}</Td>
                  <Td>
                    <Badge tone={e.isActive ? 'success' : 'slate'}>{e.isActive ? 'نشط' : 'غير نشط'}</Badge>
                  </Td>
                  <Td>{formatDate(e.createdDate)}</Td>
                  <Td>
                    <div className="flex gap-2">
                      {has(P.EditEmployee) && (
                        <Button variant="secondary" className="!px-2 !py-1.5" onClick={() => openEdit(e)}>
                          <Pencil size={14} />
                        </Button>
                      )}
                      {has(P.DeleteEmployee) && (
                        <Button
                          variant="danger"
                          className="!px-2 !py-1.5"
                          onClick={() => {
                            if (confirm(`حذف الموظف ${e.name}؟`)) deleteMut.mutate(e.employeeId)
                          }}
                        >
                          <Trash2 size={14} />
                        </Button>
                      )}
                    </div>
                  </Td>
                </tr>
              ))}
            </tbody>
          </TableShell>

          <div className="mt-4 flex items-center justify-between gap-3 text-sm">
            <div className="text-[var(--text-muted)]">
              صفحة {query.data.page} من {query.data.totalPages} — الإجمالي {formatNumber(query.data.totalCount)}
            </div>
            <div className="flex gap-2">
              <Button variant="secondary" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
                السابق
              </Button>
              <Button
                variant="secondary"
                disabled={page >= (query.data.totalPages || 1)}
                onClick={() => setPage((p) => p + 1)}
              >
                التالي
              </Button>
            </div>
          </div>
        </>
      )}

      <Modal open={open} title={editing ? 'تعديل موظف' : 'إضافة موظف'} onClose={() => setOpen(false)}>
        <div className="grid gap-3 sm:grid-cols-2">
          <Field label="الاسم *">
            <Input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
          </Field>
          <Field label="الهاتف">
            <Input value={form.phoneNumber} onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })} />
          </Field>
          <Field label="الراتب *">
            <Input
              type="number"
              value={form.salary}
              onChange={(e) => setForm({ ...form, salary: Number(e.target.value) })}
            />
          </Field>
          <Field label="نوع الراتب">
            <Select
              value={form.salaryType}
              onChange={(e) => setForm({ ...form, salaryType: Number(e.target.value) })}
            >
              <option value={0}>أسبوعي</option>
              <option value={1}>شهري</option>
            </Select>
          </Field>
          <Field label="خصم التأخير الافتراضي">
            <Input
              type="number"
              value={form.lateDeductionAmount}
              onChange={(e) => setForm({ ...form, lateDeductionAmount: Number(e.target.value) })}
            />
          </Field>
          <Field label="قيمة الساعة الإضافية">
            <Input
              type="number"
              value={form.overtimeHourAmount}
              onChange={(e) => setForm({ ...form, overtimeHourAmount: Number(e.target.value) })}
            />
          </Field>
          <Field label="عنوان العمل" className="sm:col-span-2">
            <Input value={form.workAddress} onChange={(e) => setForm({ ...form, workAddress: e.target.value })} />
          </Field>
          <label className="flex items-center gap-2 text-sm sm:col-span-2">
            <input
              type="checkbox"
              checked={form.isActive}
              onChange={(e) => setForm({ ...form, isActive: e.target.checked })}
            />
            نشط
          </label>
        </div>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setOpen(false)}>
            إلغاء
          </Button>
          <Button loading={saveMut.isPending} onClick={() => saveMut.mutate()}>
            حفظ
          </Button>
        </div>
      </Modal>
    </div>
  )
}
