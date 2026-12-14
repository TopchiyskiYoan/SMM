import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import Alert from 'react-bootstrap/Alert'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import Form from 'react-bootstrap/Form'
import { useForm } from 'react-hook-form'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { applyServerErrors } from '../utils/applyServerErrors'
import { usePageTitle } from '../utils/usePageTitle'
import { loginSchema, type LoginValues } from '../validation/schemas'

export function LoginPage() {
  usePageTitle('Log in')
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [serverError, setServerError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({ resolver: zodResolver(loginSchema), defaultValues: { email: '', password: '', rememberMe: false } })

  useEffect(() => {
    if (user) {
      const from = (location.state as { from?: string } | null)?.from
      navigate(from ?? `/profile/${user.id}`, { replace: true })
    }
  }, [user, location.state, navigate])

  async function onSubmit(values: LoginValues) {
    setServerError(null)
    try {
      await login(values)
    } catch (error) {
      setServerError(applyServerErrors(error, ['email', 'password'], setError))
    }
  }

  function handleForgotPassword() {
    // TODO: send a password reset email once email delivery is configured.
  }

  return (
    <Card className="auth-card mx-auto shadow-sm">
      <Card.Body className="p-4">
        <h1 className="h3 mb-4">Log in</h1>
        {serverError && <Alert variant="danger">{serverError}</Alert>}
        <Form noValidate onSubmit={handleSubmit(onSubmit)}>
          <Form.Group className="mb-3" controlId="login-email">
            <Form.Label>Email</Form.Label>
            <Form.Control type="email" autoComplete="email" isInvalid={!!errors.email} aria-invalid={!!errors.email} {...register('email')} />
            <Form.Control.Feedback type="invalid">{errors.email?.message}</Form.Control.Feedback>
          </Form.Group>
          <Form.Group className="mb-3" controlId="login-password">
            <Form.Label>Password</Form.Label>
            <Form.Control type="password" autoComplete="current-password" isInvalid={!!errors.password} aria-invalid={!!errors.password} {...register('password')} />
            <Form.Control.Feedback type="invalid">{errors.password?.message}</Form.Control.Feedback>
          </Form.Group>
          <div className="d-flex justify-content-between align-items-center mb-4">
            <Form.Check id="login-remember" label="Remember me" {...register('rememberMe')} />
            <Button variant="link" className="p-0" type="button" onClick={handleForgotPassword}>
              Forgot password?
            </Button>
          </div>
          <Button type="submit" className="w-100" disabled={isSubmitting}>
            {isSubmitting ? 'Logging in…' : 'Log in'}
          </Button>
        </Form>
        <p className="text-center text-secondary small mt-4 mb-0">
          New to SMM? <Link to="/register">Create an account</Link>
        </p>
      </Card.Body>
    </Card>
  )
}
