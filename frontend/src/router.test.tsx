import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from './test/fetchMock'
import { anonymous, musician, renderApp, signedInAs } from './test/renderApp'

describe('routing', () => {
  it('replaces a leftover antiforgery token when the app starts', async () => {
    document.cookie = 'XSRF-TOKEN=token-of-a-previous-session; path=/'
    const fetchMock = mockFetch({ ...signedInAs(musician) })
    renderApp('/feed')

    await screen.findByRole('heading', { name: 'Feed' })
    await waitFor(() => expect(requestsTo(fetchMock, 'GET', '/api/antiforgery/token')).toHaveLength(1))
    expect(document.cookie).toContain('XSRF-TOKEN=test-token')
  })

  it('sends anonymous users from protected pages to the login page', async () => {
    mockFetch({ ...anonymous })
    const router = renderApp('/search')

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'))
  })

  it('shows the not found page for unknown addresses', async () => {
    mockFetch({ ...anonymous })
    renderApp('/no/such/page')

    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
  })

  it('shows the forbidden page when a musician opens the admin area', async () => {
    mockFetch({ ...signedInAs(musician) })
    renderApp('/admin')

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument()
  })

  it('shows the admin placeholder to administrators', async () => {
    mockFetch({ ...signedInAs({ ...musician, role: 'Administrator' }) })
    renderApp('/admin')

    expect(await screen.findByRole('heading', { name: 'Administration' })).toBeInTheDocument()
    expect(screen.getByText(/coming soon/i)).toBeInTheDocument()
  })

  it.each([
    ['/feed', 'Feed'],
    ['/messages', 'Messages'],
  ])('shows a coming soon page at %s', async (path, title) => {
    mockFetch({ ...signedInAs(musician) })
    renderApp(path)

    expect(await screen.findByRole('heading', { name: title })).toBeInTheDocument()
  })

  it('shows the error page when a page fails to load', async () => {
    mockFetch({ ...signedInAs(musician), [`GET /api/profiles/${musician.id}`]: { status: 500 }, 'GET /api/tracks': { body: [] } })
    renderApp(`/profile/${musician.id}`)

    expect(await screen.findByRole('heading', { name: 'Something went wrong' })).toBeInTheDocument()
  })
})
