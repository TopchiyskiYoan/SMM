import type { LoginValues, RegisterValues } from '../validation/schemas'
import { apiFetch } from './client'
import type { CurrentUser } from './types'

export const authApi = {
  me: () => apiFetch<CurrentUser>('/api/auth/me'),
  login: (values: LoginValues) => apiFetch<CurrentUser>('/api/auth/login', { method: 'POST', body: values }),
  register: (values: RegisterValues) => apiFetch<CurrentUser>('/api/auth/register', { method: 'POST', body: values }),
  logout: () => apiFetch('/api/auth/logout', { method: 'POST' }),
}
