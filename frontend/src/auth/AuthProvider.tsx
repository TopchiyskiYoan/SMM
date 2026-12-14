import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { authApi } from '../api/auth'
import { ApiError, onUnauthorized, refreshAntiforgeryToken } from '../api/client'
import type { CurrentUser } from '../api/types'
import type { LoginValues, RegisterValues } from '../validation/schemas'
import { AuthContext, type AuthState } from './AuthContext'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [loading, setLoading] = useState(true)

  const refreshUser = useCallback(async () => {
    try {
      setUser(await authApi.me())
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) setUser(null)
      else throw error
    }
  }, [])

  useEffect(() => {
    let active = true
    onUnauthorized(() => setUser(null))
    const loadUser = authApi
      .me()
      .then((current) => active && setUser(current))
      .catch(() => active && setUser(null))
    // A token cookie left from an earlier session belongs to a different identity and would be rejected.
    const loadToken = refreshAntiforgeryToken().catch(() => undefined)
    Promise.all([loadUser, loadToken]).finally(() => active && setLoading(false))
    return () => {
      active = false
      onUnauthorized(undefined)
    }
  }, [])

  const login = useCallback(async (values: LoginValues) => {
    const current = await authApi.login(values)
    await refreshAntiforgeryToken()
    setUser(current)
    return current
  }, [])

  const register = useCallback(async (values: RegisterValues) => {
    const current = await authApi.register(values)
    await refreshAntiforgeryToken()
    setUser(current)
    return current
  }, [])

  const logout = useCallback(async () => {
    try {
      await authApi.logout()
    } finally {
      await refreshAntiforgeryToken()
      setUser(null)
    }
  }, [])

  const value = useMemo<AuthState>(
    () => ({ user, loading, login, register, logout, refreshUser }),
    [user, loading, login, register, logout, refreshUser],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
