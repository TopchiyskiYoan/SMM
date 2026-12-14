import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { musician, renderApp, signedInAs } from '../test/renderApp'

const summary = (id: string, name: string) => ({
  userId: id,
  displayName: name,
  city: 'Sofia',
  country: 'Bulgaria',
  profilePictureUrl: null,
  role: 'Musician',
  genres: ['Jazz'],
  instruments: ['Saxophone'],
})

function routes(totalCount = 2) {
  return {
    ...signedInAs(musician),
    'GET /api/genres': { body: [{ id: 12, name: 'Jazz' }] },
    'GET /api/instruments': { body: [{ id: 13, name: 'Saxophone' }] },
    'GET /api/profiles/search': (_: RequestInit | undefined, url: string) => ({
      body: { items: [summary('1', 'Ivan Petrov'), summary('2', 'Elena')], page: Number(new URL(url, 'http://x').searchParams.get('page') ?? 1), pageSize: 12, totalCount },
    }),
  }
}

describe('SearchPage', () => {
  it('lists musicians with links to their profiles', async () => {
    mockFetch(routes())
    renderApp('/search')

    const link = await screen.findByRole('link', { name: /Ivan Petrov/ })
    expect(link).toHaveAttribute('href', '/profile/1')
    expect(screen.getByText('2 musicians found')).toBeInTheDocument()
  })

  it('sends the chosen filters to the API and keeps them in the address', async () => {
    const fetchMock = mockFetch(routes())
    const router = renderApp('/search')

    await userEvent.type(await screen.findByLabelText('Name'), 'ivan')
    await userEvent.selectOptions(screen.getByLabelText('Genre'), 'Jazz')
    await userEvent.selectOptions(screen.getByLabelText('Instrument'), 'Saxophone')
    await userEvent.type(screen.getByLabelText('City'), 'Sofia')
    await userEvent.selectOptions(screen.getByLabelText('Role'), 'Musician')
    await userEvent.click(screen.getByRole('button', { name: 'Search' }))

    await waitFor(() => expect(router.state.location.search).toBe('?query=ivan&genreId=12&instrumentId=13&city=Sofia&role=Musician'))
    const last = requestsTo(fetchMock, 'GET', '/api/profiles/search').at(-1)!
    expect(String(last[0])).toBe('/api/profiles/search?query=ivan&genreId=12&instrumentId=13&city=Sofia&role=Musician')
  })

  it('pages through results', async () => {
    const fetchMock = mockFetch(routes(30))
    const router = renderApp('/search')

    expect(await screen.findByRole('button', { name: 'Previous' })).toBeDisabled()
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))

    await waitFor(() => expect(router.state.location.search).toBe('?page=2'))
    expect(String(requestsTo(fetchMock, 'GET', '/api/profiles/search').at(-1)![0])).toBe('/api/profiles/search?page=2')
    expect(await screen.findByText('Page 2 of 3')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Previous' })).toBeEnabled()
  })

  it('shows a message when nothing matches', async () => {
    mockFetch({ ...routes(), 'GET /api/profiles/search': { body: { items: [], page: 1, pageSize: 12, totalCount: 0 } } })
    renderApp('/search?query=zzz')

    expect(await screen.findByText('No musicians match your search.')).toBeInTheDocument()
    expect(screen.getByLabelText('Name')).toHaveValue('zzz')
  })
})
