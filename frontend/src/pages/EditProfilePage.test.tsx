import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { musician, profileOf, renderApp, signedInAs } from '../test/renderApp'

const genres = Array.from({ length: 12 }, (_, i) => ({ id: i + 1, name: `Genre ${i + 1}` }))
const instruments = [{ id: 7, name: 'Electric Guitar' }, { id: 20, name: 'Vocals' }]

function baseRoutes(extra: object = {}) {
  return {
    ...signedInAs(musician),
    [`GET /api/profiles/${musician.id}`]: { body: profileOf({ genres: [{ id: 1, name: 'Genre 1' }] }) },
    'GET /api/genres': { body: genres },
    'GET /api/instruments': { body: instruments },
    'GET /api/tracks': { body: [] },
    ...extra,
  }
}

describe('EditProfilePage', () => {
  it('prefills the form and saves changed fields and tags', async () => {
    const fetchMock = mockFetch(baseRoutes({ 'PUT /api/profiles/me': { body: profileOf() } }))
    const router = renderApp('/profile/edit')

    const name = await screen.findByLabelText('Display name')
    expect(name).toHaveValue('Alex Rivera')
    expect(screen.getByRole('checkbox', { name: 'Genre 1' })).toBeChecked()

    await userEvent.clear(screen.getByLabelText('City'))
    await userEvent.type(screen.getByLabelText('City'), 'Plovdiv')
    await userEvent.click(screen.getByRole('checkbox', { name: 'Genre 2' }))
    await userEvent.click(screen.getByRole('checkbox', { name: 'Vocals' }))
    await userEvent.click(screen.getByRole('button', { name: 'Save profile' }))

    await waitFor(() => expect(router.state.location.pathname).toBe(`/profile/${musician.id}`))
    const [, init] = requestsTo(fetchMock, 'PUT', '/api/profiles/me')[0]
    expect(JSON.parse(String(init?.body))).toMatchObject({ city: 'Plovdiv', genreIds: [1, 2], instrumentIds: [7, 20] })
  })

  it('disables further genres once ten are selected', async () => {
    mockFetch(baseRoutes({
      [`GET /api/profiles/${musician.id}`]: { body: profileOf({ genres: genres.slice(0, 10) }) },
    }))
    renderApp('/profile/edit')

    expect(await screen.findByRole('checkbox', { name: 'Genre 11' })).toBeDisabled()
    expect(screen.getByRole('checkbox', { name: 'Genre 1' })).toBeEnabled()
  })

  it('rejects a picture with a wrong file type without uploading it', async () => {
    const fetchMock = mockFetch(baseRoutes())
    renderApp('/profile/edit')

    const input = await screen.findByLabelText('Upload a new picture')
    await userEvent.upload(input, new File(['<svg/>'], 'logo.svg', { type: 'image/svg+xml' }), { applyAccept: false })

    expect(await screen.findByText('Choose a JPG, PNG or WebP image up to 5 MB.')).toBeInTheDocument()
    expect(requestsTo(fetchMock, 'PUT', '/api/profiles/me/picture')).toHaveLength(0)
  })

  it('uploads a valid picture and shows it', async () => {
    const pictureUrl = '/api/media/avatars/0123456789abcdef0123456789abcdef.png'
    const fetchMock = mockFetch(baseRoutes({ 'PUT /api/profiles/me/picture': { body: profileOf({ profilePictureUrl: pictureUrl }) } }))
    renderApp('/profile/edit')

    const input = await screen.findByLabelText('Upload a new picture')
    await userEvent.upload(input, new File(['png'], 'me.png', { type: 'image/png' }))

    expect(await screen.findByAltText("Alex Rivera's profile picture")).toHaveAttribute('src', pictureUrl)
    const [, init] = requestsTo(fetchMock, 'PUT', '/api/profiles/me/picture')[0]
    expect((init!.body as FormData).get('file')).toBeInstanceOf(File)
  })
})
