import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Button, Card, Field, Input, Modal, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { P } from '@/models'
import { payrollService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { endOfMonth, formatDate, formatMoney, formatNumber, startOfMonth, toDateInput } from '@/utils/format'

export default function PayrollPage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [periodType, setPeriodType] = useState(1)
  const [from, setFrom] = useState(toDateInput(startOfMonth()))
  const [to, setTo] = useState(toDateInput(endOfMonth()))
  const [selected, setSelected] = useState<number[]>([])
  const [payOpen, setPayOpen] = useState<{ id: number; remaining: number } | null>(null)
  const [amount, setAmount] = useState(0)

  const preview = useQuery({
    queryKey: ['payroll-preview', periodType, from, to],
    queryFn: () => payrollService.preview({ periodType, from, to }),
    enabled: false,
  })

  const items = useQuery({
    queryKey: ['payroll-items'],
    queryFn: () => payrollService.items({ take: 200 }),
  })

  const distributeMut = useMutation({
    mutationFn: () =>
      payrollService.distribute({
        periodType,
        periodStart: from,
        periodEnd: to,
        selectedEmployeeIds: selected.length ? selected : null,
      }),
    onSuccess: () => {
      toast.success('تم توزيع الرواتب')
      qc.invalidateQueries({ queryKey: ['payroll-items'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const payMut = useMutation({
    mutationFn: () => payrollService.pay(payOpen!.id, { amount }),
    onSuccess: () => {
      toast.success('تم التسديد')
      setPayOpen(null)
      qc.invalidateQueries({ queryKey: ['payroll-items'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  return (
    <div>
      <PageHeader title="الرواتب" subtitle="معاينة وتوزيع وتسديد الرواتب" />
      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard label="الموزع" value={formatMoney(items.data?.totalDistributed)} />
        <StatCard label="المدفوع" value={formatMoney(items.data?.totalPaid)} accent="success" />
        <StatCard label="المتبقي" value={formatMoney(items.data?.totalRemaining)} accent="warning" />
        <StatCard label="عدد البنود" value={formatNumber(items.data?.items.length)} accent="brand" />
      </div>

      <Card className="mb-4">
        <div className="grid gap-3 md:grid-cols-5">
          <Field label="نوع الفترة">
            <Select value={periodType} onChange={(e) => setPeriodType(Number(e.target.value))}>
              <option value={0}>أسبوعي</option>
              <option value={1}>شهري</option>
            </Select>
          </Field>
          <Field label="من"><Input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
          <Field label="إلى"><Input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
          <div className="flex items-end gap-2 md:col-span-2">
            <Button variant="secondary" loading={preview.isFetching} onClick={() => preview.refetch()}>معاينة</Button>
            {has(P.DistributePayroll) && (
              <Button
                loading={distributeMut.isPending}
                onClick={() => {
                  if (confirm('تأكيد توزيع الرواتب؟')) distributeMut.mutate()
                }}
              >
                توزيع
              </Button>
            )}
          </div>
        </div>
      </Card>

      {preview.data && (
        <>
          <h2 className="mb-2 font-bold">معاينة التوزيع — الصافي {formatMoney(preview.data.totalNetSalary)}</h2>
          <TableShell>
            <thead>
              <tr>
                <Th></Th><Th>الموظف</Th><Th>الأساسي</Th><Th>حضور</Th><Th>غياب</Th><Th>خصم تأخير</Th><Th>إضافي</Th><Th>أقساط</Th><Th>الصافي</Th>
              </tr>
            </thead>
            <tbody>
              {preview.data.items.map((p) => (
                <tr key={p.employeeId}>
                  <Td>
                    <input
                      type="checkbox"
                      checked={selected.includes(p.employeeId)}
                      onChange={(e) =>
                        setSelected((s) =>
                          e.target.checked ? [...s, p.employeeId] : s.filter((id) => id !== p.employeeId),
                        )
                      }
                    />
                  </Td>
                  <Td>{p.employeeName}</Td>
                  <Td>{formatMoney(p.baseSalary)}</Td>
                  <Td>{p.presentDays}</Td>
                  <Td>{p.absentDays}</Td>
                  <Td>{formatMoney(p.lateDeductions)}</Td>
                  <Td>{formatMoney(p.overtimeBonuses)}</Td>
                  <Td>{formatMoney(p.loanDeductions)}</Td>
                  <Td className="font-bold">{formatMoney(p.netSalary)}</Td>
                </tr>
              ))}
            </tbody>
          </TableShell>
        </>
      )}

      <h2 className="mb-2 mt-8 font-bold">بنود الرواتب</h2>
      {items.isLoading ? <Skeleton className="h-64" /> : (
        <TableShell>
          <thead>
            <tr>
              <Th>الموظف</Th><Th>الفترة</Th><Th>الصافي</Th><Th>المدفوع</Th><Th>المتبقي</Th><Th></Th>
            </tr>
          </thead>
          <tbody>
            {(items.data?.items ?? []).map((i) => (
              <tr key={i.payrollItemId}>
                <Td>{i.employeeName}</Td>
                <Td>{formatDate(i.periodStart)} → {formatDate(i.periodEnd)}</Td>
                <Td>{formatMoney(i.netSalary)}</Td>
                <Td>{formatMoney(i.paidAmount)}</Td>
                <Td>{formatMoney(i.remaining)}</Td>
                <Td>
                  {has(P.PaySalary) && i.remaining > 0 && (
                    <Button
                      className="!px-2 !py-1"
                      onClick={() => {
                        setPayOpen({ id: i.payrollItemId, remaining: i.remaining })
                        setAmount(i.remaining)
                      }}
                    >
                      تسديد
                    </Button>
                  )}
                </Td>
              </tr>
            ))}
          </tbody>
        </TableShell>
      )}

      <Modal open={!!payOpen} title="تسديد راتب" onClose={() => setPayOpen(null)}>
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
