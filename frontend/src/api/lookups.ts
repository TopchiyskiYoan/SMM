import { apiFetch } from './client'
import type { LookupItem } from './types'

export const lookupsApi = {
  genres: () => apiFetch<LookupItem[]>('/api/genres'),
  instruments: () => apiFetch<LookupItem[]>('/api/instruments'),
}
