const nf = new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 })

export function formatNumber(n: number | null | undefined) {
  if (n === null || n === undefined || Number.isNaN(n)) return '—'
  return nf.format(n)
}

export function formatMoney(n: number | null | undefined) {
  if (n === null || n === undefined || Number.isNaN(n)) return '—'
  return `${nf.format(n)} د.ع`
}

const pad = (n: number) => String(n).padStart(2, '0')

/** Local date -> yyyy-MM-dd */
export function toDateInput(d: Date = new Date()) {
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}

/** ISO/Date string -> yyyy-MM-dd (no timezone shifting; uses the date part of the string when possible) */
export function isoToDateInput(s: string | null | undefined) {
  if (!s) return ''
  const m = /^(\d{4}-\d{2}-\d{2})/.exec(s)
  if (m) return m[1]
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? '' : toDateInput(d)
}

export function formatDate(s: string | null | undefined) {
  const v = isoToDateInput(s)
  if (!v) return '—'
  const [y, m, d] = v.split('-')
  return `${d}/${m}/${y}`
}

/** ISO date-time string -> HH:mm (display) */
export function formatTime(s: string | null | undefined) {
  if (!s) return '—'
  const m = /T(\d{2}):(\d{2})/.exec(s)
  if (m) return `${m[1]}:${m[2]}`
  const m2 = /^(\d{2}):(\d{2})/.exec(s)
  return m2 ? `${m2[1]}:${m2[2]}` : '—'
}

/** ISO date-time or "HH:mm:ss" -> "HH:mm" for <input type=time> */
export function toTimeInput(s: string | null | undefined) {
  const v = formatTime(s)
  return v === '—' ? '' : v
}

/** "HH:mm" -> "HH:mm:ss" for TimeSpan binding */
export function toTimeSpan(v: string | null | undefined) {
  if (!v) return null
  return v.length === 5 ? `${v}:00` : v
}

export function currentYear() {
  return new Date().getFullYear()
}

export function addDays(d: Date, days: number) {
  const r = new Date(d)
  r.setDate(r.getDate() + days)
  return r
}

export function startOfMonth(d = new Date()) {
  return new Date(d.getFullYear(), d.getMonth(), 1)
}

export function endOfMonth(d = new Date()) {
  return new Date(d.getFullYear(), d.getMonth() + 1, 0)
}

export function initials(name: string) {
  const parts = name.trim().split(/\s+/)
  return (parts[0]?.[0] ?? '') + (parts[1]?.[0] ?? '')
}
