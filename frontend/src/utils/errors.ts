import axios from 'axios'

export function getErrorMessage(err: unknown, fallback = 'حدث خطأ غير متوقع.'): string {
  if (axios.isAxiosError(err)) {
    if (!err.response) return 'تعذر الاتصال بالخادم. تأكد من تشغيل الـ API.'
    const data = err.response.data as
      | { message?: string; title?: string; errors?: Record<string, string[]> }
      | undefined
    if (data && typeof data === 'object') {
      if (data.message) return data.message
      if (data.errors) {
        const first = Object.values(data.errors).flat()[0]
        if (first) return first
      }
      if (data.title) return data.title
    }
    if (err.response.status === 403) return 'ليس لديك صلاحية لتنفيذ هذا الإجراء.'
    if (err.response.status === 404) return 'العنصر المطلوب غير موجود.'
    if (err.response.status >= 500) return 'حدث خطأ في الخادم.'
  }
  if (err instanceof Error && err.message) return err.message
  return fallback
}
