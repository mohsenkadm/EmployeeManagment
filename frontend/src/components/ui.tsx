import { forwardRef, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react'
import { Loader2, X } from 'lucide-react'
import { cn } from '@/utils/cn'

export function PageHeader({
  title,
  subtitle,
  actions,
}: {
  title: string
  subtitle?: string
  actions?: ReactNode
}) {
  return (
    <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 className="text-2xl font-bold tracking-tight text-[var(--text)]">{title}</h1>
        {subtitle ? <p className="mt-1 text-sm text-[var(--text-muted)]">{subtitle}</p> : null}
      </div>
      {actions ? <div className="flex flex-wrap items-center gap-2">{actions}</div> : null}
    </div>
  )
}

export function StatCard({
  label,
  value,
  hint,
  onClick,
  accent = 'brand',
}: {
  label: string
  value: string | number
  hint?: string
  onClick?: () => void
  accent?: 'brand' | 'success' | 'danger' | 'warning' | 'slate'
}) {
  const accents = {
    brand: 'from-teal-500/15 to-transparent text-teal-700 dark:text-teal-300',
    success: 'from-emerald-500/15 to-transparent text-emerald-700 dark:text-emerald-300',
    danger: 'from-rose-500/15 to-transparent text-rose-700 dark:text-rose-300',
    warning: 'from-amber-500/15 to-transparent text-amber-700 dark:text-amber-300',
    slate: 'from-slate-500/15 to-transparent text-slate-700 dark:text-slate-300',
  }
  return (
    <button
      type="button"
      disabled={!onClick}
      onClick={onClick}
      className={cn(
        'rounded-2xl border border-[var(--border)] bg-[var(--bg-elevated)] p-4 text-right shadow-[var(--shadow)] transition',
        onClick && 'cursor-pointer hover:-translate-y-0.5 hover:border-brand-500/40',
        !onClick && 'cursor-default',
      )}
    >
      <div className={cn('rounded-xl bg-gradient-to-l p-3', accents[accent])}>
        <div className="text-sm font-medium opacity-80">{label}</div>
        <div className="mt-1 text-2xl font-extrabold tracking-tight">{value}</div>
        {hint ? <div className="mt-1 text-xs opacity-70">{hint}</div> : null}
      </div>
    </button>
  )
}

export const Button = forwardRef<HTMLButtonElement, ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger' | 'success'
  loading?: boolean
}>(function Button({ className, variant = 'primary', loading, disabled, children, ...props }, ref) {
  const styles = {
    primary: 'bg-brand-700 text-white hover:bg-brand-800 dark:bg-brand-500 dark:text-slate-950 dark:hover:bg-brand-400',
    secondary: 'bg-[var(--bg-muted)] text-[var(--text)] hover:brightness-95 border border-[var(--border)]',
    ghost: 'bg-transparent text-[var(--text-muted)] hover:bg-[var(--bg-muted)]',
    danger: 'bg-rose-600 text-white hover:bg-rose-700',
    success: 'bg-emerald-600 text-white hover:bg-emerald-700',
  }
  return (
    <button
      ref={ref}
      disabled={disabled || loading}
      className={cn(
        'inline-flex items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-sm font-semibold transition disabled:cursor-not-allowed disabled:opacity-50',
        styles[variant],
        className,
      )}
      {...props}
    >
      {loading ? <Loader2 className="animate-spin" size={16} /> : null}
      {children}
    </button>
  )
})

export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(function Input(
  { className, ...props },
  ref,
) {
  return (
    <input
      ref={ref}
      className={cn(
        'w-full rounded-xl border border-[var(--border)] bg-[var(--bg-elevated)] px-3 py-2.5 text-sm outline-none transition placeholder:text-[var(--text-muted)] focus:border-brand-500 focus:ring-2 focus:ring-brand-500/20',
        className,
      )}
      {...props}
    />
  )
})

export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement>>(function Select(
  { className, children, ...props },
  ref,
) {
  return (
    <select
      ref={ref}
      className={cn(
        'w-full rounded-xl border border-[var(--border)] bg-[var(--bg-elevated)] px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/20',
        className,
      )}
      {...props}
    >
      {children}
    </select>
  )
})

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(
  function Textarea({ className, ...props }, ref) {
    return (
      <textarea
        ref={ref}
        className={cn(
          'w-full rounded-xl border border-[var(--border)] bg-[var(--bg-elevated)] px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/20',
          className,
        )}
        {...props}
      />
    )
  },
)

export function Field({ label, children, className }: { label: string; children: ReactNode; className?: string }) {
  return (
    <label className={cn('flex flex-col gap-1.5 text-sm', className)}>
      <span className="font-medium text-[var(--text-muted)]">{label}</span>
      {children}
    </label>
  )
}

export function Card({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <div className={cn('rounded-2xl border border-[var(--border)] bg-[var(--bg-elevated)] p-4 shadow-[var(--shadow)]', className)}>
      {children}
    </div>
  )
}

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn('animate-pulse rounded-xl bg-[var(--bg-muted)]', className)} />
}

export function Badge({ children, tone = 'slate' }: { children: ReactNode; tone?: 'slate' | 'success' | 'danger' | 'warning' | 'brand' }) {
  const map = {
    slate: 'bg-slate-500/10 text-slate-700 dark:text-slate-200',
    success: 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-300',
    danger: 'bg-rose-500/10 text-rose-700 dark:text-rose-300',
    warning: 'bg-amber-500/10 text-amber-700 dark:text-amber-300',
    brand: 'bg-teal-500/10 text-teal-700 dark:text-teal-300',
  }
  return <span className={cn('inline-flex rounded-lg px-2 py-0.5 text-xs font-semibold', map[tone])}>{children}</span>
}

export function Modal({
  open,
  title,
  onClose,
  children,
  wide,
}: {
  open: boolean
  title: string
  onClose: () => void
  children: ReactNode
  wide?: boolean
}) {
  if (!open) return null
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <button type="button" className="absolute inset-0 bg-black/45 backdrop-blur-sm" onClick={onClose} aria-label="إغلاق" />
      <div
        className={cn(
          'relative z-10 max-h-[90vh] w-full overflow-auto rounded-2xl border border-[var(--border)] bg-[var(--bg-elevated)] shadow-2xl',
          wide ? 'max-w-4xl' : 'max-w-lg',
        )}
      >
        <div className="sticky top-0 z-10 flex items-center justify-between border-b border-[var(--border)] bg-[var(--bg-elevated)] px-5 py-4">
          <h2 className="text-lg font-bold">{title}</h2>
          <button type="button" onClick={onClose} className="rounded-lg p-1 text-[var(--text-muted)] hover:bg-[var(--bg-muted)]">
            <X size={18} />
          </button>
        </div>
        <div className="p-5">{children}</div>
      </div>
    </div>
  )
}

export function EmptyState({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="rounded-2xl border border-dashed border-[var(--border)] px-6 py-12 text-center">
      <p className="font-semibold text-[var(--text)]">{title}</p>
      {hint ? <p className="mt-1 text-sm text-[var(--text-muted)]">{hint}</p> : null}
    </div>
  )
}

export function TableShell({ children }: { children: ReactNode }) {
  return (
    <div className="overflow-auto rounded-2xl border border-[var(--border)] bg-[var(--bg-elevated)] shadow-[var(--shadow)]">
      <table className="min-w-full text-sm">{children}</table>
    </div>
  )
}

export function Th({ children, className }: { children?: ReactNode; className?: string }) {
  return (
    <th className={cn('whitespace-nowrap bg-[var(--bg-muted)] px-3 py-3 text-right text-xs font-bold text-[var(--text-muted)]', className)}>
      {children}
    </th>
  )
}

export function Td({ children, className }: { children?: ReactNode; className?: string }) {
  return <td className={cn('border-t border-[var(--border)] px-3 py-3 align-middle', className)}>{children}</td>
}
