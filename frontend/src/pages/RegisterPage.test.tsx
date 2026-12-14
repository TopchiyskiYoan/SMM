import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { anonymous, musician, renderApp } from '../test/renderApp'

async function fillForm(password = 'Str0ngPassw0rd') {
  await userEvent.type(await screen.findByLabelText('Email'), 'alex@example.com')
  await userEvent.type(screen.getByLabelText('Display name'), 'Alex Rivera')
  await userEvent.selectOptions(screen.getByLabelText('I am a'), 'Producer')
  await userEvent.type(screen.getByLabelText('Password'), password)
  await userEvent.type(screen.getByLabelText('Confirm password'), password)
}

describe('RegisterPage', () => {
  it('validates password rules before calling the API', async () => {
    const fetchMock = mockFetch({ ...anonymous })
    renderApp('/register')

    await fillForm('weakpassword')
    await userEvent.click(screen.getByRole('button', { name: 'Create account' }))

    expect(await screen.findByText('Password must contain an upper-case letter.')).toBeInTheDocument()
    expect(requestsTo(fetchMock, 'POST', '/api/auth/register')).toHaveLength(0)
  })

  it('shows a server field error next to the email field', async () => {
    mockFetch({
      ...anonymous,
      'POST /api/auth/register': { status: 400, body: { status: 400, title: 'One or more validation errors occurred.', errors: { Email: ['This email is already registered.'] } } },
    })
    renderApp('/register')

    await fillForm()
    await userEvent.click(screen.getByRole('button', { name: 'Create account' }))

    expect(await screen.findByText('This email is already registered.')).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveAttribute('aria-invalid', 'true')
  })

  it('creates the account with the chosen role and opens profile editing', async () => {
    const fetchMock = mockFetch({
      ...anonymous,
      'POST /api/auth/register': { body: { ...musician, role: 'Producer' } },
      [`GET /api/profiles/${musician.id}`]: { body: { userId: musician.id, displayName: 'Alex Rivera', biography: null, country: null, city: null, profilePictureUrl: null, role: 'Producer', isVerified: false, genres: [], instruments: [], trackCount: 0, memberSince: '2026-12-01T00:00:00Z' } },
      'GET /api/genres': { body: [] },
      'GET /api/instruments': { body: [] },
    })
    const router = renderApp('/register')

    await fillForm()
    await userEvent.click(screen.getByRole('button', { name: 'Create account' }))

    expect(await screen.findByRole('heading', { name: 'Edit profile' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/profile/edit')
    const [, init] = requestsTo(fetchMock, 'POST', '/api/auth/register')[0]
    expect(JSON.parse(String(init?.body))).toMatchObject({ role: 'Producer', displayName: 'Alex Rivera' })
  })
})
