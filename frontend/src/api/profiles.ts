import type { ProfileValues } from '../validation/schemas'
import { apiFetch } from './client'
import type { PagedResult, Profile, ProfileSummary } from './types'

export interface ProfileSearchParams {
  query?: string
  genreId?: string
  instrumentId?: string
  city?: string
  role?: string
  page?: string
}

export const profilesApi = {
  get: (userId: string) => apiFetch<Profile>(`/api/profiles/${encodeURIComponent(userId)}`),
  update: (values: ProfileValues) => apiFetch<Profile>('/api/profiles/me', { method: 'PUT', body: values }),
  setPicture: (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return apiFetch<Profile>('/api/profiles/me/picture', { method: 'PUT', body: form })
  },
  removePicture: () => apiFetch('/api/profiles/me/picture', { method: 'DELETE' }),
  search: (params: ProfileSearchParams) => {
    const query = new URLSearchParams()
    Object.entries(params).forEach(([key, value]) => {
      if (value) query.set(key, value)
    })
    return apiFetch<PagedResult<ProfileSummary>>(`/api/profiles/search?${query}`)
  },
}
