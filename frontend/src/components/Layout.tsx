import Container from 'react-bootstrap/Container'
import Nav from 'react-bootstrap/Nav'
import NavDropdown from 'react-bootstrap/NavDropdown'
import Navbar from 'react-bootstrap/Navbar'
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { Avatar } from './Avatar'
import { LoadingSpinner } from './LoadingSpinner'

export function Layout() {
  const { user, loading, logout } = useAuth()
  const navigate = useNavigate()

  async function handleLogout() {
    await logout()
    navigate('/login')
  }

  return (
    <div className="d-flex flex-column min-vh-100">
      <Navbar expand="md" bg="dark" data-bs-theme="dark" className="app-navbar" collapseOnSelect>
        <Container>
          <Navbar.Brand as={Link} to="/" className="fw-bold">
            <span className="brand-mark" aria-hidden="true">♪</span> SMM
          </Navbar.Brand>
          <Navbar.Toggle aria-controls="main-nav" />
          <Navbar.Collapse id="main-nav">
            {user && (
              <Nav className="me-auto">
                <Nav.Link as={NavLink} to="/feed">Feed</Nav.Link>
                <Nav.Link as={NavLink} to="/search">Find musicians</Nav.Link>
                <Nav.Link as={NavLink} to="/messages">Messages</Nav.Link>
                {user.role === 'Administrator' && <Nav.Link as={NavLink} to="/admin">Admin</Nav.Link>}
              </Nav>
            )}
            <Nav className="ms-auto align-items-md-center">
              {!loading && !user && (
                <>
                  <Nav.Link as={NavLink} to="/login">Log in</Nav.Link>
                  <Nav.Link as={NavLink} to="/register">Sign up</Nav.Link>
                </>
              )}
              {user && (
                <NavDropdown
                  align="end"
                  id="account-menu"
                  title={
                    <span className="d-inline-flex align-items-center gap-2">
                      <Avatar name={user.displayName} url={user.profilePictureUrl} size={28} />
                      <span>{user.displayName}</span>
                    </span>
                  }
                >
                  <NavDropdown.Item as={Link} to={`/profile/${user.id}`}>My profile</NavDropdown.Item>
                  <NavDropdown.Item as={Link} to="/profile/edit">Edit profile</NavDropdown.Item>
                  <NavDropdown.Item as={Link} to="/tracks/new">Upload track</NavDropdown.Item>
                  <NavDropdown.Divider />
                  <NavDropdown.Item as="button" onClick={handleLogout}>Log out</NavDropdown.Item>
                </NavDropdown>
              )}
            </Nav>
          </Navbar.Collapse>
        </Container>
      </Navbar>

      <main className="flex-grow-1 py-4">
        <Container>{loading ? <LoadingSpinner /> : <Outlet />}</Container>
      </main>

      <footer className="border-top py-3 small text-secondary">
        <Container>SMM — Social Media for Musicians</Container>
      </footer>
    </div>
  )
}
