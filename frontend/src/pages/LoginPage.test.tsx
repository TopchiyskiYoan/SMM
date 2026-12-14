import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { anonymous, musician, profileOf, renderApp } from '../test/renderApp'

describe('LoginPage', () => {
  it('shows validation messages and does not call the API when submitted empty', async () => {
    const fetchMock = mockFetch({ ...anonymous })
    renderApp('/login')

    await userEvent.click(await screen.findByRole('button', { name: 'Log in' }))

    expect(await screen.findByText('Email is required.')).toBeInTheDocument()
    expect(screen.getByText('Password is required.')).toBeInTheDocument()
    expect(requestsTo(fetchMock, 'POST', '/api/auth/login')).toHaveLength(0)
  })

  it('shows the server message for invalid credentials', async () => {
    mockFetch({
      ...anonymous,
      'POST /api/auth/login': { status: 401, body: { status: 401, title: 'Authentication failed', detail: 'Invalid email or password.' } },
    })
    renderApp('/login')

    await userEvent.type(await screen.findByLabelText('Email'), 'alex@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'WrongPassw0rd')
    await userEvent.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
  })

  it('signs in and opens the user profile', async () => {
    const fetchMock = mockFetch({
      ...anonymous,
      'POST /api/auth/login': { body: musician },
      [`GET /api/profiles/${musician.id}`]: { body: profileOf() },
      'GET /api/tracks': { body: [] },
    })
    renderApp('/login')

    await userEvent.type(await screen.findByLabelText('Email'), 'alex@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'Str0ngPassw0rd')
    await userEvent.click(screen.getByRole('button', { name: 'Log in' }))

    expect(await screen.findByRole('heading', { name: 'Alex Rivera' })).toBeInTheDocument()
    const [, init] = requestsTo(fetchMock, 'POST', '/api/auth/login')[0]
    expect(JSON.parse(String(init?.body))).toEqual({ email: 'alex@example.com', password: 'Str0ngPassw0rd', rememberMe: false })
  })

  it('has a forgot password button that does not navigate or call the API yet', async () => {
    const fetchMock = mockFetch({ ...anonymous })
    const router = renderApp('/login')
    const button = await screen.findByRole('button', { name: 'Forgot password?' })
    const callsBefore = fetchMock.mock.calls.length

    await userEvent.click(button)

    expect(router.state.location.pathname).toBe('/login')
    expect(fetchMock.mock.calls.length).toBe(callsBefore)
  })

  it('redirects a signed-in user away from the login page', async () => {
    mockFetch({
      'GET /api/auth/me': { body: musician },
      [`GET /api/profiles/${musician.id}`]: { body: profileOf() },
      'GET /api/tracks': { body: [] },
    })
    const router = renderApp('/login')

    await waitFor(() => expect(router.state.location.pathname).toBe(`/profile/${musician.id}`))
  })
})
