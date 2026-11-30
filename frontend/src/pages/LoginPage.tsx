import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { useAuth } from '@/context/AuthContext'
import { useToast } from '@/context/ToastContext'
import { Button, Field, Input } from '@/components/ui'
import { getErrorMessage } from '@/utils/errors'

export default function LoginPage() {
  const { token, login, loading } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const [username, setUsername] = useState('admin')
  const [password, setPassword] = useState('')
  const [busy, setBusy] = useState(false)

  if (!loading && token) return <Navigate to="/" replace />

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    try {
      await login(username.trim(), password)
      toast.success('تم تسجيل الدخول بنجاح')
      navigate('/', { replace: true })
    } catch (err) {
      toast.error(getErrorMessage(err, 'اسم المستخدم أو كلمة المرور غير صحيحة.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden px-4">
      <div className="absolute inset-0 bg-[radial-gradient(circle_at_20%_20%,rgba(20,184,166,0.22),transparent_40%),radial-gradient(circle_at_80%_0%,rgba(15,118,110,0.18),transparent_35%),linear-gradient(160deg,#071816,#0f2926_45%,#f4f7f6)] dark:bg-[radial-gradient(circle_at_20%_20%,rgba(45,212,191,0.12),transparent_40%),linear-gradient(160deg,#020807,#0b1211)]" />
      <form
        onSubmit={onSubmit}
        className="relative w-full max-w-md rounded-3xl border border-white/20 bg-[color-mix(in_srgb,var(--bg-elevated)_92%,transparent)] p-8 shadow-2xl backdrop-blur"
      >
        <div className="mb-8 text-center">
          <div className="mx-auto mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-brand-700 text-xl font-black text-white shadow-lg shadow-teal-900/30">
            ح
          </div>
          <h1 className="text-2xl font-extrabold">برنامج حامد</h1>
          <p className="mt-1 text-sm text-[var(--text-muted)]">تسجيل الدخول إلى نظام إدارة الموظفين</p>
        </div>
        <div className="space-y-4">
          <Field label="اسم المستخدم">
            <Input value={username} onChange={(e) => setUsername(e.target.value)} autoComplete="username" required />
          </Field>
          <Field label="كلمة المرور">
            <Input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete="current-password"
              required
            />
          </Field>
          <Button type="submit" className="w-full" loading={busy}>
            تسجيل الدخول
          </Button>
        </div>
      </form>
    </div>
  )
}
