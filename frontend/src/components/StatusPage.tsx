import { Link } from 'react-router-dom'
import { usePageTitle } from '../utils/usePageTitle'

interface StatusPageProps {
  code: string
  title: string
  message: string
}

export function StatusPage({ code, title, message }: StatusPageProps) {
  usePageTitle(title)

  return (
    <section className="status-page text-center py-5">
      <p className="status-code">{code}</p>
      <h1 className="h3">{title}</h1>
      <p className="text-secondary mx-auto status-message">{message}</p>
      <Link to="/" className="btn btn-primary">
        Back to the home page
      </Link>
    </section>
  )
}
