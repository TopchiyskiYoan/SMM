import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { musician, profileOf, renderApp, signedInAs } from '../test/renderApp'

const otherId = '22222222-2222-2222-2222-222222222222'

const track = (overrides: object = {}) => ({
  id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
  title: 'First Song',
  description: 'Recorded live',
  isDemo: true,
  audioUrl: '/api/media/audio/0123456789abcdef0123456789abcdef.mp3',
  coverImageUrl: null,
  createdAt: '2026-12-05T10:00:00Z',
  owner: { userId: musician.id, displayName: musician.displayName, profilePictureUrl: null },
  ...overrides,
})

describe('ProfilePage', () => {
  it('shows profile details, tags and playable tracks', async () => {
    mockFetch({
      ...signedInAs(musician),
      [`GET /api/profiles/${musician.id}`]: { body: profileOf({ trackCount: 1 }) },
      'GET /api/tracks': { body: [track()] },
    })
    renderApp(`/profile/${musician.id}`)

    expect(await screen.findByRole('heading', { name: 'Alex Rivera' })).toBeInTheDocument()
    expect(screen.getByText('Sofia, Bulgaria')).toBeInTheDocument()
    expect(screen.getByText('Rock')).toBeInTheDocument()
    expect(screen.getByText('Electric Guitar')).toBeInTheDocument()
    expect(screen.getByText('Guitarist.')).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'First Song' })).toBeInTheDocument()
    expect(screen.getByText('Demo')).toBeInTheDocument()
    expect(screen.getByLabelText('Play First Song')).toHaveAttribute('src', track().audioUrl)
  })

  it('offers edit and delete only on the own profile', async () => {
    mockFetch({
      ...signedInAs(musician),
      [`GET /api/profiles/${otherId}`]: { body: profileOf({ userId: otherId, displayName: 'Maya' }) },
      'GET /api/tracks': { body: [track({ owner: { userId: otherId, displayName: 'Maya', profilePictureUrl: null } })] },
    })
    renderApp(`/profile/${otherId}`)

    expect(await screen.findByRole('heading', { name: 'First Song' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Edit profile' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /delete/i })).not.toBeInTheDocument()
  })

  it('deletes an own track after confirmation', async () => {
    const fetchMock = mockFetch({
      ...signedInAs(musician),
      [`GET /api/profiles/${musician.id}`]: { body: profileOf({ trackCount: 1 }) },
      'GET /api/tracks': { body: [track()] },
      [`DELETE /api/tracks/${track().id}`]: { status: 204 },
    })
    renderApp(`/profile/${musician.id}`)

    await userEvent.click(await screen.findByRole('button', { name: 'Delete First Song' }))
    const dialog = await screen.findByRole('dialog')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Delete' }))

    await waitFor(() => expect(screen.queryByRole('heading', { name: 'First Song' })).not.toBeInTheDocument())
    expect(requestsTo(fetchMock, 'DELETE', `/api/tracks/${track().id}`)).toHaveLength(1)
    expect(screen.getByText(/no tracks yet/i)).toBeInTheDocument()
  })

  it('lets an administrator delete other users tracks', async () => {
    mockFetch({
      ...signedInAs({ ...musician, role: 'Administrator' }),
      [`GET /api/profiles/${otherId}`]: { body: profileOf({ userId: otherId, displayName: 'Maya' }) },
      'GET /api/tracks': { body: [track({ owner: { userId: otherId, displayName: 'Maya', profilePictureUrl: null } })] },
    })
    renderApp(`/profile/${otherId}`)

    expect(await screen.findByRole('button', { name: 'Delete First Song' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Edit First Song' })).not.toBeInTheDocument()
  })

  it('shows the not found page for an unknown profile', async () => {
    mockFetch({
      ...signedInAs(musician),
      [`GET /api/profiles/${otherId}`]: { status: 404, body: { status: 404, title: 'Not found', detail: 'Profile not found.' } },
      'GET /api/tracks': { body: [] },
    })
    renderApp(`/profile/${otherId}`)

    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })
})
