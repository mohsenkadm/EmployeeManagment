import { api, clean } from './api'
import type { ReportDefinition, ReportResult } from '@/models'

export interface ReportParams {
  search?: string
  from?: string
  to?: string
  year?: number
  status?: string
}

export const reportsService = {
  definitions: () => api.get<ReportDefinition[]>('/reports').then((r) => r.data),
  run: (key: string, q: ReportParams) =>
    api.get<ReportResult>(`/reports/${key}`, { params: clean({ ...q }) }).then((r) => r.data),
  export: async (key: string, q: ReportParams) => {
    const res = await api.get<Blob>(`/reports/${key}/export`, {
      params: clean({ ...q }),
      responseType: 'blob',
    })
    const cd = (res.headers['content-disposition'] as string | undefined) ?? ''
    const m = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(cd)
    const name = m ? decodeURIComponent(m[1]) : `${key}.xlsx`
    const url = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = url
    a.download = name
    document.body.appendChild(a)
    a.click()
    a.remove()
    URL.revokeObjectURL(url)
  },
}
