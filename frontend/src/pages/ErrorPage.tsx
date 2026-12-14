import { useRouteError } from 'react-router-dom'
import { ApiError } from '../api/client'
import { StatusPage } from '../components/StatusPage'
import { ForbiddenPage } from './ForbiddenPage'
import { NotFoundPage } from './NotFoundPage'

export function ErrorPage() {
  const error = useRouteError()

  if (error instanceof ApiError && error.status === 404) return <NotFoundPage />
  if (error instanceof ApiError && error.status === 403) return <ForbiddenPage />

  return (
    <StatusPage
      code="500"
      title="Something went wrong"
      message="An unexpected error occurred while loading this page. Please try again in a moment."
    />
  )
}
