import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { Button, Card, Field, Input, PageHeader, Skeleton, Textarea } from '@/components/ui'
import { useToast } from '@/context/ToastContext'
import type { SaveSettingsRequest } from '@/models'
import { settingsService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { toTimeInput, toTimeSpan } from '@/utils/format'

export default function SettingsPage() {
  const toast = useToast()
  const qc = useQueryClient()
  const settings = useQuery({ queryKey: ['settings'], queryFn: settingsService.get })
  const rules = useQuery({ queryKey: ['late-rules'], queryFn: settingsService.lateRules })
  const [form, setForm] = useState<SaveSettingsRequest | null>(null)
  const [rulesText, setRulesText] = useState('')

  useEffect(() => {
    if (settings.data) {
      setForm({
        workStartTime: toTimeInput(settings.data.workStartTime) || '07:00',
        workEndTime: toTimeInput(settings.data.workEndTime) || '15:00',
        lateGraceMinutes: settings.data.lateGraceMinutes,
        overtimeGraceMinutes: settings.data.overtimeGraceMinutes,
        defaultLateDeductionAmount: settings.data.defaultLateDeductionAmount,
        defaultOvertimeHourAmount: settings.data.defaultOvertimeHourAmount,
        pointPrice: settings.data.pointPrice,
      })
    }
  }, [settings.data])

  useEffect(() => {
    if (rules.data) {
      setRulesText(
        rules.data
          .map((r) => `${r.fromMinutes}|${r.toMinutes ?? ''}|${r.deductionAmount}`)
          .join('\n'),
      )
    }
  }, [rules.data])

  const saveSettingsMut = useMutation({
    mutationFn: () => {
      if (!form) throw new Error('لا توجد بيانات')
      return settingsService.save({
        ...form,
        workStartTime: toTimeSpan(form.workStartTime)!,
        workEndTime: toTimeSpan(form.workEndTime)!,
      })
    },
    onSuccess: () => {
      toast.success('تم حفظ الإعدادات')
      qc.invalidateQueries({ queryKey: ['settings'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const saveRulesMut = useMutation({
    mutationFn: () => {
      const parsed = rulesText
        .split('\n')
        .map((l) => l.trim())
        .filter(Boolean)
        .map((line) => {
          const [from, to, amount] = line.split('|')
          return {
            fromMinutes: Number(from),
            toMinutes: to === '' || to == null ? null : Number(to),
            deductionAmount: Number(amount),
          }
        })
      return settingsService.saveLateRules(parsed)
    },
    onSuccess: () => {
      toast.success('تم حفظ قواعد التأخير')
      qc.invalidateQueries({ queryKey: ['late-rules'] })
    },
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  if (settings.isLoading || !form) return <Skeleton className="h-96" />

  return (
    <div>
      <PageHeader title="الإعدادات" subtitle="أوقات الدوام وقواعد التأخير وسعر النقطة" />
      <div className="grid gap-4 xl:grid-cols-2">
        <Card>
          <h2 className="mb-4 text-lg font-bold">أوقات الدوام</h2>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="بداية الدوام"><Input type="time" value={form.workStartTime} onChange={(e) => setForm({ ...form, workStartTime: e.target.value })} /></Field>
            <Field label="نهاية الدوام"><Input type="time" value={form.workEndTime} onChange={(e) => setForm({ ...form, workEndTime: e.target.value })} /></Field>
            <Field label="سماح التأخير (د)"><Input type="number" value={form.lateGraceMinutes} onChange={(e) => setForm({ ...form, lateGraceMinutes: Number(e.target.value) })} /></Field>
            <Field label="سماح الإضافي (د)"><Input type="number" value={form.overtimeGraceMinutes} onChange={(e) => setForm({ ...form, overtimeGraceMinutes: Number(e.target.value) })} /></Field>
            <Field label="خصم تأخير افتراضي"><Input type="number" value={form.defaultLateDeductionAmount} onChange={(e) => setForm({ ...form, defaultLateDeductionAmount: Number(e.target.value) })} /></Field>
            <Field label="مكافأة الساعة الإضافية"><Input type="number" value={form.defaultOvertimeHourAmount} onChange={(e) => setForm({ ...form, defaultOvertimeHourAmount: Number(e.target.value) })} /></Field>
            <Field label="سعر النقطة" className="sm:col-span-2"><Input type="number" value={form.pointPrice} onChange={(e) => setForm({ ...form, pointPrice: Number(e.target.value) })} /></Field>
          </div>
          <div className="mt-4 flex justify-end">
            <Button loading={saveSettingsMut.isPending} onClick={() => saveSettingsMut.mutate()}>حفظ الإعدادات</Button>
          </div>
        </Card>

        <Card>
          <h2 className="mb-2 text-lg font-bold">قواعد شرائح خصم التأخير</h2>
          <p className="mb-3 text-sm text-[var(--text-muted)]">صيغة كل سطر: من|إلى|مبلغ — اترك «إلى» فارغاً للشريحة المفتوحة</p>
          <Textarea rows={10} value={rulesText} onChange={(e) => setRulesText(e.target.value)} />
          <div className="mt-4 flex justify-end">
            <Button loading={saveRulesMut.isPending} onClick={() => saveRulesMut.mutate()}>حفظ القواعد</Button>
          </div>
        </Card>
      </div>
    </div>
  )
}
