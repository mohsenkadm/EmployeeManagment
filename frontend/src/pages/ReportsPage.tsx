import { useQuery } from '@tanstack/react-query'
import { useMemo, useState } from 'react'
import { Button, Card, EmptyState, Field, Input, PageHeader, Select, Skeleton, StatCard, TableShell, Td, Th } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { P } from '@/models'
import { reportsService } from '@/services'
import { getErrorMessage } from '@/utils/errors'
import { currentYear, formatNumber } from '@/utils/format'

export default function ReportsPage() {
  const { has } = useAuth()
  const toast = useToast()
  const [key, setKey] = useState('employees_all')
  const [search, setSearch] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [year, setYear] = useState(currentYear())
  const [status, setStatus] = useState('all')
  const [exporting, setExporting] = useState(false)

  const defs = useQuery({ queryKey: ['report-defs'], queryFn: reportsService.definitions })
  const params = useMemo(() => ({ search, from, to, year, status }), [search, from, to, year, status])
  const report = useQuery({
    queryKey: ['report', key, params],
    queryFn: () => reportsService.run(key, params),
    enabled: has(P.ViewReports),
  })

  const groups = useMemo(() => {
    const map = new Map<string, { key: string; title: string }[]>()
    for (const d of defs.data ?? []) {
      const list = map.get(d.group) ?? []
      list.push(d)
      map.set(d.group, list)
    }
    return [...map.entries()]
  }, [defs.data])

  async function onExport() {
    setExporting(true)
    try {
      await reportsService.export(key, params)
      toast.success('تم تنزيل ملف Excel')
    } catch (e) {
      toast.error(getErrorMessage(e))
    } finally {
      setExporting(false)
    }
  }

  return (
    <div>
      <PageHeader
        title="التقارير والتصدير"
        actions={
          has(P.ExportReports) ? (
            <Button loading={exporting} onClick={onExport}>تنزيل Excel</Button>
          ) : null
        }
      />

      <Card className="mb-4">
        <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-6">
          <Field label="التقرير" className="xl:col-span-2">
            <Select value={key} onChange={(e) => setKey(e.target.value)}>
              {groups.map(([group, items]) => (
                <optgroup key={group} label={group}>
                  {items.map((i) => (
                    <option key={i.key} value={i.key}>{i.title}</option>
                  ))}
                </optgroup>
              ))}
            </Select>
          </Field>
          <Field label="بحث"><Input value={search} onChange={(e) => setSearch(e.target.value)} /></Field>
          <Field label="من"><Input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
          <Field label="إلى"><Input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></Field>
          <Field label="السنة"><Input type="number" value={year} onChange={(e) => setYear(Number(e.target.value))} /></Field>
          <Field label="الحالة">
            <Select value={status} onChange={(e) => setStatus(e.target.value)}>
              <option value="all">الكل</option>
              <option value="active">نشط / معتمد</option>
              <option value="inactive">غير نشط / غير معتمد</option>
            </Select>
          </Field>
        </div>
      </Card>

      {report.isLoading ? (
        <div className="grid gap-3 sm:grid-cols-4 mb-4">{Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-24" />)}</div>
      ) : (
        <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          {(report.data?.stats ?? []).map((s) => (
            <StatCard key={s.label} label={s.label} value={formatNumber(s.value)} />
          ))}
        </div>
      )}

      {report.isLoading ? <Skeleton className="h-80" /> : !report.data?.rows.length ? (
        <EmptyState title="لا توجد صفوف لهذا التقرير" />
      ) : (
        <TableShell>
          <thead>
            <tr>{report.data.columns.map((c) => <Th key={c}>{c}</Th>)}</tr>
          </thead>
          <tbody>
            {report.data.rows.map((row, idx) => (
              <tr key={idx}>
                {report.data!.columns.map((c) => (
                  <Td key={c}>{String(row[c] ?? '—')}</Td>
                ))}
              </tr>
            ))}
          </tbody>
        </TableShell>
      )}
      <p className="mt-3 text-sm text-[var(--text-muted)]">{formatNumber(report.data?.rowCount)} صف</p>
    </div>
  )
}
