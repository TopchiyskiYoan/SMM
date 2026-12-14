import { vi } from 'vitest'

export type MockResponse = { status?: number; body?: unknown }
type Handler = (init: RequestInit | undefined, url: string) => MockResponse | Promise<MockResponse>

export function jsonResponse({ status = 200, body }: MockResponse): Response {
  if (status === 204 || body === undefined) return new Response(null, { status })
  const contentType = status >= 400 ? 'application/problem+json' : 'application/json'
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })
}

/** Routes are matched by "METHOD /path" (query string ignored) or by "/path" for any method. */
export function mockFetch(routes: Record<string, MockResponse | Handler>) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input.toString()
    const path = url.split('?')[0]
    const method = (init?.method ?? 'GET').toUpperCase()

    if (path === '/api/antiforgery/token') {
      document.cookie = 'XSRF-TOKEN=test-token; path=/'
      return jsonResponse({ status: 204 })
    }

    const route = routes[`${method} ${path}`] ?? routes[path]
    if (!route) return jsonResponse({ status: 404, body: { title: 'Not found', status: 404 } })

    const result = typeof route === 'function' ? await route(init, url) : route
    return jsonResponse(result)
  })

  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

export function requestsTo(fetchMock: ReturnType<typeof mockFetch>, method: string, path: string) {
  return fetchMock.mock.calls.filter(
    ([input, init]) => String(input).split('?')[0] === path && (init?.method ?? 'GET').toUpperCase() === method,
  )
}
