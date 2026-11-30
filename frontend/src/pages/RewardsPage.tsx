import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Badge, Button, Card, Field, Input, Modal, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { P, pointSourceLabels, rewardStatusLabels } from '@/models'
import { employeesService, pointsService, rewardsService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { currentYear, formatDate, formatMoney, formatNumber } from '@/utils/format'

export default function RewardsPage() {
  const { has } = useAuth()
  const toast = useToast()
  const qc = useQueryClient()
  const [year, setYear] = useState(currentYear())
  const [tab, setTab] = useState<'points' | 'rewards'>('points')
  const [open, setOpen] = useState(false)
  const [payOpen, setPayOpen] = useState<{ id: number; remaining: number } | null>(null)
  const [amount, setAmount] = useState(0)
  const [form, setForm] = useState({ employeeId: 0, pointTypeId: 0, points: 1, reason: '' })

  const ledger = useQuery({ queryKey: ['points', year], queryFn: () => pointsService.ledger({ year }) })
  const rewards = useQuery({ queryKey: ['rewards', year], queryFn: () => rewardsService.list(year) })
  const types = useQuery({ queryKey: ['point-types'], queryFn: pointsService.types, enabled: open })
  const employees = useQuery({
    queryKey: ['employees-mini'],
    queryFn: () => employeesService.list({ isActive: true, page: 1, pageSize: 500 }),
    enabled: open,
  })

  const addMut = useMutation({
    mutationFn: () => pointsService.add(form),
    onSuccess: () => {
      toast.success('تمت إضافة النقاط')
      setOpen(false)
      qc.invalidateQueries({ queryKey: ['points'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const calcAllMut = useMutation({
    mutationFn: () => rewardsService.calculateAll(year),
    onSuccess: (r) => {
      toast.success(`تم احتساب ${r.created} مكافأة`)
      qc.invalidateQueries({ queryKey: ['rewards'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const approveMut = useMutation({
    mutationFn: (id: number) => rewardsService.approve(id),
    onSuccess: () => {
      toast.success('تم الاعتماد')
      qc.invalidateQueries({ queryKey: ['rewards'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const payMut = useMutation({
    mutationFn: () => rewardsService.pay(payOpen!.id, { amount }),
    onSuccess: () => {
      toast.success('تم التسديد')
      setPayOpen(null)
      qc.invalidateQueries({ queryKey: ['rewards'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  return (
    <div>
      <PageHeader
        title="النقاط والمكافآت"
        actions={
          <div className="flex gap-2">
            {has(P.AddPoints) && <Button onClick={() => setOpen(true)}>إضافة نقاط</Button>}
            {has(P.ViewRewards) && (
              <Button
                variant="secondary"
                loading={calcAllMut.isPending}
                onClick={() => {
                  if (confirm('احتساب المكافآت للجميع؟')) calcAllMut.mutate()
                }}
              >
                احتساب للجميع
              </Button>
            )}
          </div>
        }
      />

      <Card className="mb-4">
        <div className="flex flex-wrap items-end gap-3">
          <Field label="السنة">
            <Input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))} />
          </Field>
          <Button variant={tab === 'points' ? 'primary' : 'secondary'} onClick={() => setTab('points')}>سجل النقاط</Button>
          <Button variant={tab === 'rewards' ? 'primary' : 'secondary'} onClick={() => setTab('rewards')}>المكافآت السنوية</Button>
        </div>
      </Card>

      {tab === 'points' ? (
        <>
          <div className="mb-4"><StatCard label="إجمالي النقاط الموقعة" value={formatNumber(ledger.data?.totalSignedPoints)} accent="brand" /></div>
          {ledger.isLoading ? <Skeleton className="h-64" /> : (
            <TableShell>
              <thead><tr><Th>الموظف</Th><Th>النوع</Th><Th>النقاط</Th><Th>المصدر</Th><Th>السبب</Th><Th>التاريخ</Th></tr></thead>
              <tbody>
                {(ledger.data?.items ?? []).map((p) => (
                  <tr key={p.pointLedgerId}>
                    <Td>{p.employeeName}</Td>
                    <Td>{p.pointTypeName || '—'}</Td>
                    <Td>{formatNumber(p.signedPoints)}</Td>
                    <Td>{pointSourceLabels[p.source]}</Td>
                    <Td>{p.reason || '—'}</Td>
                    <Td>{formatDate(p.createdAt)}</Td>
                  </tr>
                ))}
              </tbody>
            </TableShell>
          )}
        </>
      ) : (
        <>
          <div className="mb-4 grid gap-3 sm:grid-cols-3">
            <StatCard label="الإجمالي" value={formatMoney(rewards.data?.totalAmount)} />
            <StatCard label="المدفوع" value={formatMoney(rewards.data?.totalPaid)} accent="success" />
            <StatCard label="المتبقي" value={formatMoney(rewards.data?.totalRemaining)} accent="warning" />
          </div>
          {rewards.isLoading ? <Skeleton className="h-64" /> : (
            <TableShell>
              <thead><tr><Th>الموظف</Th><Th>النقاط</Th><Th>سعر النقطة</Th><Th>الإجمالي</Th><Th>المدفوع</Th><Th>الحالة</Th><Th></Th></tr></thead>
              <tbody>
                {(rewards.data?.items ?? []).map((r) => (
                  <tr key={r.annualRewardPayoutId}>
                    <Td>{r.employeeName}</Td>
                    <Td>{formatNumber(r.pointsUsed)}</Td>
                    <Td>{formatMoney(r.pointPriceSnapshot)}</Td>
                    <Td>{formatMoney(r.totalAmount)}</Td>
                    <Td>{formatMoney(r.paidAmount)}</Td>
                    <Td><Badge tone={r.status >= 3 ? 'success' : r.status === 1 ? 'brand' : 'warning'}>{rewardStatusLabels[r.status]}</Badge></Td>
                    <Td>
                      <div className="flex gap-2">
                        {has(P.ApproveRewards) && r.status === 0 && (
                          <Button className="!px-2 !py-1" onClick={() => approveMut.mutate(r.annualRewardPayoutId)}>اعتماد</Button>
                        )}
                        {has(P.PayRewards) && r.status >= 1 && r.remaining > 0 && (
                          <Button className="!px-2 !py-1" variant="success" onClick={() => { setPayOpen({ id: r.annualRewardPayoutId, remaining: r.remaining }); setAmount(r.remaining) }}>تسديد</Button>
                        )}
                      </div>
                    </Td>
                  </tr>
                ))}
              </tbody>
            </TableShell>
          )}
        </>
      )}

      <Modal open={open} title="إضافة نقاط" onClose={() => setOpen(false)}>
        <div className="grid gap-3">
          <Field label="الموظف">
            <Select value={form.employeeId} onChange={(e) => setForm({ ...form, employeeId: Number(e.target.value) })}>
              <option value={0}>اختر...</option>
              {(employees.data?.items ?? []).map((e) => <option key={e.employeeId} value={e.employeeId}>{e.name}</option>)}
            </Select>
          </Field>
          <Field label="نوع النقاط">
            <Select value={form.pointTypeId} onChange={(e) => setForm({ ...form, pointTypeId: Number(e.target.value) })}>
              <option value={0}>اختر...</option>
              {(types.data ?? []).map((t) => <option key={t.pointTypeId} value={t.pointTypeId}>{t.name}</option>)}
            </Select>
          </Field>
          <Field label="النقاط"><Input type="number" value={form.points} onChange={(e) => setForm({ ...form, points: Number(e.target.value) })} /></Field>
          <Field label="السبب"><Input value={form.reason} onChange={(e) => setForm({ ...form, reason: e.target.value })} /></Field>
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => setOpen(false)}>إلغاء</Button>
            <Button loading={addMut.isPending} onClick={() => addMut.mutate()}>حفظ</Button>
          </div>
        </div>
      </Modal>

      <Modal open={!!payOpen} title="تسديد مكافأة" onClose={() => setPayOpen(null)}>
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
