import { api } from './api'
import type { LateRule, SaveSettingsRequest, SystemSettings } from '@/models'

export const settingsService = {
  get: () => api.get<SystemSettings>('/settings').then((r) => r.data),
  save: (b: SaveSettingsRequest) => api.put<SystemSettings>('/settings', b).then((r) => r.data),
  lateRules: () => api.get<LateRule[]>('/settings/late-rules').then((r) => r.data),
  saveLateRules: (rules: { fromMinutes: number; toMinutes: number | null; deductionAmount: number }[]) =>
    api.put('/settings/late-rules', { rules }).then((r) => r.data),
}
