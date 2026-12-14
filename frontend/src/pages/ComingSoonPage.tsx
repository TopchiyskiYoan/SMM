import Card from 'react-bootstrap/Card'
import { usePageTitle } from '../utils/usePageTitle'

export function ComingSoonPage({ title, description }: { title: string; description: string }) {
  usePageTitle(title)

  return (
    <section className="mx-auto content-narrow">
      <h1 className="h3 mb-3">{title}</h1>
      <Card className="text-center py-5 shadow-sm">
        <Card.Body>
          <div className="display-6 mb-3" aria-hidden="true">🎶</div>
          <p className="lead mb-1">Coming soon</p>
          <p className="text-secondary mb-0">{description}</p>
        </Card.Body>
      </Card>
    </section>
  )
}
