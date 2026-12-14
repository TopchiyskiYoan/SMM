import type { TrackValues } from '../validation/schemas'
import { apiFetch } from './client'
import type { Track } from './types'

function trackForm(values: TrackValues) {
  const form = new FormData()
  form.append('title', values.title)
  form.append('description', values.description)
  form.append('isDemo', String(values.isDemo))
  return form
}

export const tracksApi = {
  byUser: (userId: string) => apiFetch<Track[]>(`/api/tracks?userId=${encodeURIComponent(userId)}`),
  get: (trackId: string) => apiFetch<Track>(`/api/tracks/${encodeURIComponent(trackId)}`),
  create: (values: TrackValues, audio: File, cover: File | null) => {
    const form = trackForm(values)
    form.append('audio', audio)
    if (cover) form.append('cover', cover)
    return apiFetch<Track>('/api/tracks', { method: 'POST', body: form })
  },
  update: (trackId: string, values: TrackValues, cover: File | null, removeCover: boolean) => {
    const form = trackForm(values)
    form.append('removeCover', String(removeCover))
    if (cover) form.append('cover', cover)
    return apiFetch<Track>(`/api/tracks/${encodeURIComponent(trackId)}`, { method: 'PUT', body: form })
  },
  remove: (trackId: string) => apiFetch(`/api/tracks/${encodeURIComponent(trackId)}`, { method: 'DELETE' }),
}
