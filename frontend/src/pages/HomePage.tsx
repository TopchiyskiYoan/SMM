import Card from 'react-bootstrap/Card'
import Col from 'react-bootstrap/Col'
import Row from 'react-bootstrap/Row'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { usePageTitle } from '../utils/usePageTitle'

const actions = [
  { title: 'Your profile', text: 'Show your genres, instruments and music.', to: (id: string) => `/profile/${id}` },
  { title: 'Upload a track', text: 'Share a song or a demo with the community.', to: () => '/tracks/new' },
  { title: 'Find musicians', text: 'Search by name, genre, instrument or city.', to: () => '/search' },
]

export function HomePage() {
  const { user } = useAuth()
  usePageTitle('Home')

  if (!user) {
    return (
      <section className="hero text-center py-5">
        <h1 className="display-5 fw-bold mb-3">The social network for musicians</h1>
        <p className="lead text-secondary mx-auto hero-text mb-4">
          Build your music profile, share your tracks and find the people you want to play, produce and record with.
        </p>
        <div className="d-flex justify-content-center gap-2">
          <Link to="/register" className="btn btn-primary btn-lg">Create an account</Link>
          <Link to="/login" className="btn btn-outline-primary btn-lg">Log in</Link>
        </div>
      </section>
    )
  }

  return (
    <section>
      <h1 className="h3 mb-4">Welcome back, {user.displayName}</h1>
      <Row xs={1} md={3} className="g-3">
        {actions.map((action) => (
          <Col key={action.title}>
            <Card as={Link} to={action.to(user.id)} className="h-100 shadow-sm text-decoration-none action-card">
              <Card.Body>
                <Card.Title>{action.title}</Card.Title>
                <Card.Text className="text-secondary">{action.text}</Card.Text>
              </Card.Body>
            </Card>
          </Col>
        ))}
      </Row>
    </section>
  )
}
