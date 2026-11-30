import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Button, Card, Field, Input, Modal, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th, EmptyState } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { P, PunchMode } from '@/models'
import { attendanceService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { formatDate, formatMoney, formatNumber, formatTime, toDateInput } from '@/utils/format'

export default function AttendancePage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [date, setDate] = useState(toDateInput())
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('all')
  const [selected, setSelected] = useState<number[]>([])
  const [bulkOpen, setBulkOpen] = useState(false)
  const [mode, setMode] = useState<number>(PunchMode.CheckIn)
  const [punchTime, setPunchTime] = useState('')
  const [histPage, setHistPage] = useState(1)

  const roster = useQuery({
    queryKey: ['attendance-roster', date, search, status],
    queryFn: () => attendanceService.roster({ date, activeOnly: true, search, status }),
  })

  const history = useQuery({
    queryKey: ['attendance-history', histPage],
    queryFn: () => attendanceService.history({ page: histPage, pageSize: 25 }),
  })

  const bulkMut = useMutation({
    mutationFn: () =>
      attendanceService.bulkPunch({
        employeeIds: selected,
        date,
        mode,
        punchTime: mode === PunchMode.Absent ? null : punchTime || null,
      }),
    onSuccess: (r) => {
      toast.success(`نجاح: ${r.successCount} — تخطي: ${r.skippedCount}`)
      setBulkOpen(false)
      setSelected([])
      qc.invalidateQueries({ queryKey: ['attendance-roster'] })
      qc.invalidateQueries({ queryKey: ['attendance-history'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const deleteMut = useMutation({
    mutationFn: (id: number) => attendanceService.remove(id),
    onSuccess: () => {
      toast.success('تم حذف السجل')
      qc.invalidateQueries({ queryKey: ['attendance-roster'] })
      qc.invalidateQueries({ queryKey: ['attendance-history'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const items = roster.data?.items ?? []

  return (
    <div>
      <PageHeader
        title="الحضور والانصراف"
        subtitle="ملخص اليوم وسجل الحضور مع التسجيل الجماعي"
        actions={
          has(P.RecordAttendance) ? (
            <Button
              onClick={() => {
                setBulkOpen(true)
                setPunchTime(new Date().toTimeString().slice(0, 5))
              }}
              disabled={!selected.length}
            >
              تسجيل جماعي ({selected.length})
            </Button>
          ) : null
        }
      />

      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="حاضرون" value={formatNumber(roster.data?.presentCount)} accent="success" />
        <StatCard label="غائبون" value={formatNumber(roster.data?.absentCount)} accent="danger" />
        <StatCard label="متأخرون" value={formatNumber(roster.data?.lateCount)} accent="warning" />
        <StatCard label="نسبة الحضور" value={`${formatNumber(roster.data?.attendanceRatePercent)}%`} accent="brand" />
      </div>

      <Card className="mb-4">
        <div className="grid gap-3 md:grid-cols-4">
          <Field label="اليوم">
            <Input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
          </Field>
          <Field label="بحث">
            <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="اسم الموظف" />
          </Field>
          <Field label="حالة اليوم">
            <Select value={status} onChange={(e) => setStatus(e.target.value)}>
              <option value="all">الكل</option>
              <option value="none">غير مسجّل</option>
              <option value="waiting">بانتظار انصراف</option>
              <option value="done">مكتمل</option>
              <option value="absent">غائب</option>
              <option value="late">متأخر</option>
            </Select>
          </Field>
          <div className="flex items-end gap-2">
            <Button
              variant="secondary"
              onClick={() => setSelected(items.map((i) => i.employeeId))}
            >
              تحديد الكل
            </Button>
            <Button variant="ghost" onClick={() => setSelected([])}>
              إلغاء
            </Button>
          </div>
        </div>
      </Card>

      {roster.isLoading ? (
        <Skeleton className="mb-6 h-64" />
      ) : !items.length ? (
        <EmptyState title="لا يوجد موظفون في الملخص" />
      ) : (
        <TableShell>
          <thead>
            <tr>
              <Th></Th>
              <Th>الموظف</Th>
              <Th>الحالة</Th>
              <Th>حضور</Th>
              <Th>انصراف</Th>
            </tr>
          </thead>
          <tbody>
            {items.map((row) => (
              <tr key={row.employeeId}>
                <Td>
                  <input
                    type="checkbox"
                    checked={selected.includes(row.employeeId)}
                    onChange={(e) =>
                      setSelected((s) =>
                        e.target.checked ? [...s, row.employeeId] : s.filter((id) => id !== row.employeeId),
                      )
                    }
                  />
                </Td>
                <Td className="font-semibold">{row.name}</Td>
                <Td>{row.statusText}</Td>
                <Td>{row.checkInText || '—'}</Td>
                <Td>{row.checkOutText || '—'}</Td>
              </tr>
            ))}
          </tbody>
        </TableShell>
      )}

      <h2 className="mb-3 mt-8 text-lg font-bold">سجل الحضور</h2>
      {history.isLoading ? (
        <Skeleton className="h-64" />
      ) : (
        <>
          <TableShell>
            <thead>
              <tr>
                <Th>التاريخ</Th>
                <Th>الموظف</Th>
                <Th>دخول</Th>
                <Th>خروج</Th>
                <Th>ساعات</Th>
                <Th>تأخير</Th>
                <Th>خصم</Th>
                <Th>إضافي</Th>
                <Th></Th>
              </tr>
            </thead>
            <tbody>
              {(history.data?.items ?? []).map((a) => (
                <tr key={a.attendanceId}>
                  <Td>{formatDate(a.date)}</Td>
                  <Td>{a.employeeName}</Td>
                  <Td>{formatTime(a.checkInTime)}</Td>
                  <Td>{formatTime(a.checkOutTime)}</Td>
                  <Td>{formatNumber(a.workedHours)}</Td>
                  <Td>{formatNumber(a.lateMinutes)}</Td>
                  <Td>{formatMoney(a.lateDeductionValue)}</Td>
                  <Td>{formatMoney(a.overtimeBonusValue)}</Td>
                  <Td>
                    {has(P.DeleteAttendance) && (
                      <Button
                        variant="danger"
                        className="!px-2 !py-1"
                        onClick={() => {
                          if (confirm('حذف سجل الحضور؟')) deleteMut.mutate(a.attendanceId)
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
          <div className="mt-3 flex justify-end gap-2">
            <Button variant="secondary" disabled={histPage <= 1} onClick={() => setHistPage((p) => p - 1)}>
              السابق
            </Button>
            <Button
              variant="secondary"
              disabled={histPage >= (history.data?.totalPages || 1)}
              onClick={() => setHistPage((p) => p + 1)}
            >
              التالي
            </Button>
          </div>
        </>
      )}

      <Modal open={bulkOpen} title="تسجيل جماعي" onClose={() => setBulkOpen(false)}>
        <div className="space-y-3">
          <Field label="النوع">
            <Select value={mode} onChange={(e) => setMode(Number(e.target.value))}>
              <option value={0}>حضور</option>
              <option value={1}>انصراف</option>
              <option value={2}>غياب</option>
            </Select>
          </Field>
          {mode !== PunchMode.Absent && (
            <Field label="الوقت">
              <Input type="time" value={punchTime} onChange={(e) => setPunchTime(e.target.value)} />
            </Field>
          )}
          <p className="text-sm text-[var(--text-muted)]">المحددون: {selected.length}</p>
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setBulkOpen(false)}>
              إلغاء
            </Button>
            <Button loading={bulkMut.isPending} onClick={() => bulkMut.mutate()}>
              تأكيد
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  )
}
