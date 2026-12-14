import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { ForbiddenPage } from '../pages/ForbiddenPage'
import { LoadingSpinner } from './LoadingSpinner'

export function ProtectedRoute({ roles }: { roles?: string[] }) {
  const { user, loading } = useAuth()
  const location = useLocation()

  if (loading) return <LoadingSpinner />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (roles && !roles.includes(user.role)) return <ForbiddenPage />

  return <Outlet />
}
