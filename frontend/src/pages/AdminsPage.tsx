import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge, Button, EmptyState, Field, Input, Modal, PageHeader, Skeleton, TableShell, Td, Th } from '@/components/ui'
import { useToast } from '@/context/ToastContext'
import type { AdminFlags, AdminUser, SaveAdminRequest } from '@/models'
import { adminsService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { formatDate } from '@/utils/format'

const defaultFlags = (): AdminFlags => ({
  canAccessEmployees: true,
  canAccessAttendance: true,
  canAccessPayroll: true,
  canAccessLoans: true,
  canAccessLeaves: true,
  canAccessRewards: true,
  canAccessReports: true,
  canAccessSettings: false,
  canManageAdmins: false,
  canAddEmployee: true,
  canEditEmployee: true,
  canDeleteEmployee: false,
  canRecordAttendance: true,
  canEditAttendance: true,
  canDeleteAttendance: false,
  canAddLoan: true,
  canPayInstallment: true,
  canDistributePayroll: true,
  canPaySalary: true,
  canAddPoints: true,
  canDeductPoints: true,
  canApproveRewards: true,
  canPayRewards: true,
  canExportReports: true,
  canRecalculateRewards: false,
  canManageLeaves: true,
})

const flagLabels: Record<keyof AdminFlags, string> = {
  canAccessEmployees: 'شاشة الموظفين',
  canAccessAttendance: 'شاشة الحضور',
  canAccessPayroll: 'شاشة الرواتب',
  canAccessLoans: 'شاشة القروض',
  canAccessLeaves: 'شاشة الإجازات',
  canAccessRewards: 'شاشة المكافآت',
  canAccessReports: 'شاشة التقارير',
  canAccessSettings: 'شاشة الإعدادات',
  canManageAdmins: 'إدارة المديرين',
  canAddEmployee: 'إضافة موظف',
  canEditEmployee: 'تعديل موظف',
  canDeleteEmployee: 'حذف موظف',
  canRecordAttendance: 'تسجيل حضور',
  canEditAttendance: 'تعديل حضور',
  canDeleteAttendance: 'حذف حضور',
  canAddLoan: 'إضافة قرض',
  canPayInstallment: 'تسديد أقساط',
  canDistributePayroll: 'توزيع رواتب',
  canPaySalary: 'تسديد رواتب',
  canAddPoints: 'إضافة نقاط',
  canDeductPoints: 'خصم نقاط',
  canApproveRewards: 'اعتماد مكافآت',
  canPayRewards: 'تسديد مكافآت',
  canExportReports: 'تصدير تقارير',
  canRecalculateRewards: 'إعادة احتساب',
  canManageLeaves: 'إدارة إجازات',
}

export default function AdminsPage() {
  const toast = useToast()
  const qc = useQueryClient()
  const list = useQuery({ queryKey: ['admins'], queryFn: adminsService.list })
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<AdminUser | null>(null)
  const [form, setForm] = useState<SaveAdminRequest>({
    username: '',
    password: '',
    fullName: '',
    isActive: true,
    flags: defaultFlags(),
  })

  const saveMut = useMutation({
    mutationFn: async () => {
      if (editing) {
        return adminsService.update(editing.adminId, {
          password: form.password || undefined,
          fullName: form.fullName,
          isActive: form.isActive,
          flags: form.flags,
        })
      }
      return adminsService.create({
        username: form.username!,
        password: form.password!,
        fullName: form.fullName,
        isActive: form.isActive,
        flags: form.flags,
      })
    },
    onSuccess: () => {
      toast.success(editing ? 'تم تعديل المدير' : 'تمت إضافة المدير')
      setOpen(false)
      qc.invalidateQueries({ queryKey: ['admins'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const deleteMut = useMutation({
    mutationFn: (id: number) => adminsService.remove(id),
    onSuccess: () => {
      toast.success('تم حذف المدير')
      qc.invalidateQueries({ queryKey: ['admins'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  function openCreate() {
    setEditing(null)
    setForm({ username: '', password: '', fullName: '', isActive: true, flags: defaultFlags() })
    setOpen(true)
  }

  function openEdit(a: AdminUser) {
    setEditing(a)
    setForm({ username: a.username, password: '', fullName: a.fullName, isActive: a.isActive, flags: { ...a.flags } })
    setOpen(true)
  }

  return (
    <div>
      <PageHeader title="المديرين والصلاحيات" actions={<Button onClick={openCreate}>إضافة مدير</Button>} />
      {list.isLoading ? <Skeleton className="h-72" /> : !list.data?.length ? <EmptyState title="لا يوجد مديرون" /> : (
        <TableShell>
          <thead>
            <tr>
              <Th>المستخدم</Th>
              <Th>الاسم</Th>
              <Th>نشط</Th>
              <Th>تاريخ الإنشاء</Th>
              <Th></Th>
            </tr>
          </thead>
          <tbody>
            {list.data.map((a) => (
              <tr key={a.adminId}>
                <Td className="font-semibold">{a.username}</Td>
                <Td>{a.fullName}</Td>
                <Td><Badge tone={a.isActive ? 'success' : 'slate'}>{a.isActive ? 'نشط' : 'موقوف'}</Badge></Td>
                <Td>{formatDate(a.createdDate)}</Td>
                <Td>
                  <div className="flex gap-2">
                    <Button variant="secondary" className="!px-2 !py-1" onClick={() => openEdit(a)}>تعديل</Button>
                    <Button
                      variant="danger"
                      className="!px-2 !py-1"
                      onClick={() => {
                        if (confirm(`حذف المدير ${a.username}؟`)) deleteMut.mutate(a.adminId)
                      }}
                    >
                      حذف
                    </Button>
                  </div>
                </Td>
              </tr>
            ))}
          </tbody>
        </TableShell>
      )}

      <Modal open={open} title={editing ? 'تعديل مدير' : 'إضافة مدير'} onClose={() => setOpen(false)} wide>
        <div className="grid gap-3 sm:grid-cols-2">
          <Field label="اسم المستخدم">
            <Input value={form.username ?? ''} disabled={!!editing} onChange={(e) => setForm({ ...form, username: e.target.value })} />
          </Field>
          <Field label={editing ? 'كلمة المرور (اتركها فارغة للإبقاء)' : 'كلمة المرور'}>
            <Input type="password" value={form.password ?? ''} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          </Field>
          <Field label="الاسم الكامل" className="sm:col-span-2">
            <Input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
          </Field>
          <label className="flex items-center gap-2 text-sm sm:col-span-2">
            <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
            نشط
          </label>
        </div>
        <div className="mt-5 grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {(Object.keys(flagLabels) as (keyof AdminFlags)[]).map((key) => (
            <label key={key} className="flex items-center gap-2 rounded-xl border border-[var(--border)] px-3 py-2 text-sm">
              <input
                type="checkbox"
                checked={form.flags[key]}
                onChange={(e) => setForm({ ...form, flags: { ...form.flags, [key]: e.target.checked } })}
              />
              {flagLabels[key]}
            </label>
          ))}
        </div>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setOpen(false)}>إلغاء</Button>
          <Button loading={saveMut.isPending} onClick={() => saveMut.mutate()}>حفظ</Button>
        </div>
      </Modal>
    </div>
  )
}
