import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router-dom'
import { AuthProvider } from '../auth/AuthProvider'
import { routes } from '../router'

export function renderApp(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  render(
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>,
  )
  return router
}

export const musician = {
  id: '11111111-1111-1111-1111-111111111111',
  email: 'alex@example.com',
  displayName: 'Alex Rivera',
  role: 'Musician',
  profilePictureUrl: null,
}

export const anonymous = { 'GET /api/auth/me': { status: 401, body: { status: 401, title: 'Unauthorized' } } }
export const signedInAs = (user: object) => ({ 'GET /api/auth/me': { body: user } })

export const profileOf = (overrides: object = {}) => ({
  userId: musician.id,
  displayName: musician.displayName,
  biography: 'Guitarist.',
  country: 'Bulgaria',
  city: 'Sofia',
  profilePictureUrl: null,
  role: 'Musician',
  isVerified: false,
  genres: [{ id: 19, name: 'Rock' }],
  instruments: [{ id: 7, name: 'Electric Guitar' }],
  trackCount: 0,
  memberSince: '2026-12-01T10:00:00Z',
  ...overrides,
})
