import { createContext } from 'react'
import type { CurrentUser } from '../api/types'
import type { LoginValues, RegisterValues } from '../validation/schemas'

export interface AuthState {
  user: CurrentUser | null
  loading: boolean
  login: (values: LoginValues) => Promise<CurrentUser>
  register: (values: RegisterValues) => Promise<CurrentUser>
  logout: () => Promise<void>
  refreshUser: () => Promise<void>
}

export const AuthContext = createContext<AuthState | undefined>(undefined)
