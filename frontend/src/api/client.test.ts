import { describe, expect, it } from 'vitest'
import { mockFetch, requestsTo } from '../test/fetchMock'
import { ApiError, apiFetch } from './client'

describe('apiFetch', () => {
  it('returns parsed JSON for successful GET without antiforgery header', async () => {
    const fetchMock = mockFetch({ 'GET /api/genres': { body: [{ id: 1, name: 'Rock' }] } })

    const result = await apiFetch<{ id: number; name: string }[]>('/api/genres')

    expect(result).toEqual([{ id: 1, name: 'Rock' }])
    const [, init] = requestsTo(fetchMock, 'GET', '/api/genres')[0]
    expect(new Headers(init?.headers).has('X-XSRF-TOKEN')).toBe(false)
    expect(init?.credentials).toBe('same-origin')
  })

  it('fetches an antiforgery token first and sends it on unsafe requests', async () => {
    const fetchMock = mockFetch({ 'POST /api/auth/logout': { status: 204 } })

    const result = await apiFetch('/api/auth/logout', { method: 'POST' })

    expect(result).toBeUndefined()
    expect(requestsTo(fetchMock, 'GET', '/api/antiforgery/token')).toHaveLength(1)
    const [, init] = requestsTo(fetchMock, 'POST', '/api/auth/logout')[0]
    expect(new Headers(init?.headers).get('X-XSRF-TOKEN')).toBe('test-token')
  })

  it('reuses an existing XSRF-TOKEN cookie', async () => {
    document.cookie = 'XSRF-TOKEN=existing%2Btoken; path=/'
    const fetchMock = mockFetch({ 'PUT /api/profiles/me': { body: {} } })

    await apiFetch('/api/profiles/me', { method: 'PUT', body: { displayName: 'x' } })

    expect(requestsTo(fetchMock, 'GET', '/api/antiforgery/token')).toHaveLength(0)
    const [, init] = requestsTo(fetchMock, 'PUT', '/api/profiles/me')[0]
    const headers = new Headers(init?.headers)
    expect(headers.get('X-XSRF-TOKEN')).toBe('existing+token')
    expect(headers.get('Content-Type')).toBe('application/json')
    expect(init?.body).toBe('{"displayName":"x"}')
  })

  it('sends FormData as-is without a JSON content type', async () => {
    const fetchMock = mockFetch({ 'POST /api/tracks': { status: 201, body: { id: 'x' } } })
    const form = new FormData()
    form.append('title', 'Song')

    await apiFetch('/api/tracks', { method: 'POST', body: form })

    const [, init] = requestsTo(fetchMock, 'POST', '/api/tracks')[0]
    expect(init?.body).toBe(form)
    expect(new Headers(init?.headers).has('Content-Type')).toBe(false)
  })

  it('throws ApiError with camelCase field errors from validation problems', async () => {
    mockFetch({
      'POST /api/auth/register': {
        status: 400,
        body: { title: 'One or more validation errors occurred.', status: 400, errors: { Email: ['This email is already registered.'], GenreIds: ['Bad'] } },
      },
    })

    const error = await apiFetch('/api/auth/register', { method: 'POST', body: {} }).catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    const apiError = error as ApiError
    expect(apiError.status).toBe(400)
    expect(apiError.fieldErrors).toEqual({ email: ['This email is already registered.'], genreIds: ['Bad'] })
  })

  it('uses the problem detail as the error message', async () => {
    mockFetch({ 'POST /api/auth/login': { status: 401, body: { title: 'Authentication failed', status: 401, detail: 'Invalid email or password.' } } })

    const error = (await apiFetch('/api/auth/login', { method: 'POST', body: {} }).catch((e: unknown) => e)) as ApiError

    expect(error.status).toBe(401)
    expect(error.message).toBe('Invalid email or password.')
  })

  it('gives a friendly message for rate limiting and empty error bodies', async () => {
    mockFetch({ 'POST /api/auth/login': { status: 429 } })

    const error = (await apiFetch('/api/auth/login', { method: 'POST', body: {} }).catch((e: unknown) => e)) as ApiError

    expect(error.status).toBe(429)
    expect(error.message).toBe('Too many attempts. Please wait a minute and try again.')
  })
})
