import Spinner from 'react-bootstrap/Spinner'

export function LoadingSpinner({ label = 'Loading…' }: { label?: string }) {
  return (
    <div className="d-flex justify-content-center align-items-center gap-2 py-5 text-secondary" role="status">
      <Spinner animation="border" size="sm" />
      <span>{label}</span>
    </div>
  )
}
