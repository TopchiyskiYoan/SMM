import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { musician, profileOf, renderApp, signedInAs } from '../test/renderApp'

const trackId = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'
const existing = {
  id: trackId,
  title: 'Draft',
  description: 'Rough mix',
  isDemo: true,
  audioUrl: '/api/media/audio/0123456789abcdef0123456789abcdef.mp3',
  coverImageUrl: '/api/media/covers/0123456789abcdef0123456789abcdef.png',
  createdAt: '2026-12-05T10:00:00Z',
  owner: { userId: musician.id, displayName: musician.displayName, profilePictureUrl: null },
}

describe('TrackFormPage', () => {
  it('requires an audio file before uploading', async () => {
    const fetchMock = mockFetch({ ...signedInAs(musician) })
    renderApp('/tracks/new')

    await userEvent.type(await screen.findByLabelText('Title'), 'New Song')
    await userEvent.click(screen.getByRole('button', { name: 'Upload track' }))

    expect(await screen.findByText('Choose an audio file.')).toBeInTheDocument()
    expect(requestsTo(fetchMock, 'POST', '/api/tracks')).toHaveLength(0)
  })

  it('uploads a new track and returns to the profile', async () => {
    const fetchMock = mockFetch({
      ...signedInAs(musician),
      'POST /api/tracks': { status: 201, body: existing },
      [`GET /api/profiles/${musician.id}`]: { body: profileOf() },
      'GET /api/tracks': { body: [existing] },
    })
    const router = renderApp('/tracks/new')

    await userEvent.type(await screen.findByLabelText('Title'), 'New Song')
    await userEvent.click(screen.getByLabelText('This is a demo'))
    await userEvent.upload(screen.getByLabelText('Audio file'), new File(['ID3'], 'song.mp3', { type: 'audio/mpeg' }))
    await userEvent.click(screen.getByRole('button', { name: 'Upload track' }))

    await waitFor(() => expect(router.state.location.pathname).toBe(`/profile/${musician.id}`))
    const form = requestsTo(fetchMock, 'POST', '/api/tracks')[0][1]?.body as FormData
    expect(form.get('title')).toBe('New Song')
    expect(form.get('isDemo')).toBe('true')
    expect((form.get('audio') as File).name).toBe('song.mp3')
    expect(form.get('cover')).toBeNull()
  })

  it('shows server validation errors next to the audio field', async () => {
    mockFetch({
      ...signedInAs(musician),
      'POST /api/tracks': { status: 400, body: { status: 400, title: 'One or more validation errors occurred.', errors: { Audio: ['Upload an MP3, WAV, OGG, M4A or FLAC file up to 20 MB.'] } } },
    })
    renderApp('/tracks/new')

    await userEvent.type(await screen.findByLabelText('Title'), 'Fake')
    await userEvent.upload(screen.getByLabelText('Audio file'), new File(['text'], 'song.mp3', { type: 'audio/mpeg' }))
    await userEvent.click(screen.getByRole('button', { name: 'Upload track' }))

    expect(await screen.findByText('Upload an MP3, WAV, OGG, M4A or FLAC file up to 20 MB.')).toBeInTheDocument()
  })

  it('edits an existing track and can remove its cover', async () => {
    const fetchMock = mockFetch({
      ...signedInAs(musician),
      [`GET /api/tracks/${trackId}`]: { body: existing },
      [`PUT /api/tracks/${trackId}`]: { body: { ...existing, title: 'Final', coverImageUrl: null } },
      [`GET /api/profiles/${musician.id}`]: { body: profileOf() },
      'GET /api/tracks': { body: [] },
    })
    const router = renderApp(`/tracks/${trackId}/edit`)

    const title = await screen.findByLabelText('Title')
    expect(title).toHaveValue('Draft')
    expect(screen.queryByLabelText('Audio file')).not.toBeInTheDocument()
    await userEvent.clear(title)
    await userEvent.type(title, 'Final')
    await userEvent.click(screen.getByLabelText('Remove the current cover'))
    await userEvent.click(screen.getByRole('button', { name: 'Save changes' }))

    await waitFor(() => expect(router.state.location.pathname).toBe(`/profile/${musician.id}`))
    const form = requestsTo(fetchMock, 'PUT', `/api/tracks/${trackId}`)[0][1]?.body as FormData
    expect(form.get('title')).toBe('Final')
    expect(form.get('removeCover')).toBe('true')
  })

  it('shows access denied when editing someone else’s track', async () => {
    mockFetch({
      ...signedInAs(musician),
      [`GET /api/tracks/${trackId}`]: { body: { ...existing, owner: { userId: 'someone-else', displayName: 'Maya', profilePictureUrl: null } } },
    })
    renderApp(`/tracks/${trackId}/edit`)

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument()
  })
})
