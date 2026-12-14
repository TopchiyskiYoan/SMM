const ANTIFORGERY_COOKIE = 'XSRF-TOKEN'
const ANTIFORGERY_HEADER = 'X-XSRF-TOKEN'
const SAFE_METHODS = ['GET', 'HEAD']

type FieldErrors = Record<string, string[]>

interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: FieldErrors
}

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: FieldErrors

  constructor(status: number, message: string, fieldErrors: FieldErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

interface RequestOptions {
  method?: string
  body?: unknown
  signal?: AbortSignal
}

let unauthorizedHandler: (() => void) | undefined

export function onUnauthorized(handler: (() => void) | undefined) {
  unauthorizedHandler = handler
}

function readCookie(name: string): string | undefined {
  const entry = document.cookie.split('; ').find((c) => c.startsWith(`${name}=`))
  return entry ? decodeURIComponent(entry.slice(name.length + 1)) : undefined
}

export async function refreshAntiforgeryToken(): Promise<void> {
  await fetch('/api/antiforgery/token', { credentials: 'same-origin' })
}

async function antiforgeryToken(): Promise<string | undefined> {
  if (!readCookie(ANTIFORGERY_COOKIE)) {
    await refreshAntiforgeryToken()
  }
  return readCookie(ANTIFORGERY_COOKIE)
}

function toCamelCase(key: string): string {
  const name = key.replace(/^\$\./, '')
  return name.charAt(0).toLowerCase() + name.slice(1)
}

function defaultMessage(status: number): string {
  if (status === 429) return 'Too many attempts. Please wait a minute and try again.'
  if (status === 401) return 'Please log in to continue.'
  if (status === 403) return 'You do not have permission to do that.'
  if (status === 404) return 'The requested item was not found.'
  if (status === 413) return 'The file is too large.'
  if (status >= 500) return 'Something went wrong on our side. Please try again.'
  return 'The request could not be completed.'
}

async function toApiError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {}
  try {
    problem = (await response.json()) as ProblemDetails
  } catch {
    problem = {}
  }

  const fieldErrors = Object.fromEntries(
    Object.entries(problem.errors ?? {}).map(([key, messages]) => [toCamelCase(key), messages]),
  )
  const message = problem.detail ?? (response.status === 400 && problem.title ? problem.title : defaultMessage(response.status))

  return new ApiError(response.status, message, fieldErrors)
}

export async function apiFetch<T = void>(path: string, { method = 'GET', body, signal }: RequestOptions = {}): Promise<T> {
  const headers = new Headers({ Accept: 'application/json' })
  let payload: BodyInit | undefined

  if (body instanceof FormData) {
    payload = body
  } else if (body !== undefined) {
    headers.set('Content-Type', 'application/json')
    payload = JSON.stringify(body)
  }

  if (!SAFE_METHODS.includes(method.toUpperCase())) {
    const token = await antiforgeryToken()
    if (token) headers.set(ANTIFORGERY_HEADER, token)
  }

  const response = await fetch(path, { method, headers, body: payload, signal, credentials: 'same-origin' })

  if (!response.ok) {
    if (response.status === 401) unauthorizedHandler?.()
    throw await toApiError(response)
  }

  if (response.status === 204 || response.headers.get('Content-Length') === '0') {
    return undefined as T
  }

  return (await response.json()) as T
}
