import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import Alert from 'react-bootstrap/Alert'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import Form from 'react-bootstrap/Form'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { applyServerErrors } from '../utils/applyServerErrors'
import { usePageTitle } from '../utils/usePageTitle'
import { LIMITS, registerSchema, ROLES, type RegisterValues } from '../validation/schemas'

const FIELDS = ['email', 'displayName', 'role', 'password', 'confirmPassword'] as const

export function RegisterPage() {
  usePageTitle('Sign up')
  const { user, register: registerAccount } = useAuth()
  const navigate = useNavigate()
  const [justRegistered, setJustRegistered] = useState(false)
  const [serverError, setServerError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { email: '', displayName: '', role: 'Musician', password: '', confirmPassword: '' },
  })

  useEffect(() => {
    if (user) navigate(justRegistered ? '/profile/edit' : `/profile/${user.id}`, { replace: true })
  }, [user, justRegistered, navigate])

  async function onSubmit(values: RegisterValues) {
    setServerError(null)
    setJustRegistered(true)
    try {
      await registerAccount(values)
    } catch (error) {
      setJustRegistered(false)
      setServerError(applyServerErrors(error, FIELDS, setError))
    }
  }

  return (
    <Card className="auth-card mx-auto shadow-sm">
      <Card.Body className="p-4">
        <h1 className="h3 mb-4">Create your account</h1>
        {serverError && <Alert variant="danger">{serverError}</Alert>}
        <Form noValidate onSubmit={handleSubmit(onSubmit)}>
          <Form.Group className="mb-3" controlId="register-email">
            <Form.Label>Email</Form.Label>
            <Form.Control type="email" autoComplete="email" isInvalid={!!errors.email} aria-invalid={!!errors.email} {...register('email')} />
            <Form.Control.Feedback type="invalid">{errors.email?.message}</Form.Control.Feedback>
          </Form.Group>
          <Form.Group className="mb-3" controlId="register-display-name">
            <Form.Label>Display name</Form.Label>
            <Form.Control maxLength={LIMITS.displayName} autoComplete="nickname" isInvalid={!!errors.displayName} aria-invalid={!!errors.displayName} {...register('displayName')} />
            <Form.Control.Feedback type="invalid">{errors.displayName?.message}</Form.Control.Feedback>
          </Form.Group>
          <Form.Group className="mb-3" controlId="register-role">
            <Form.Label>I am a</Form.Label>
            <Form.Select isInvalid={!!errors.role} aria-invalid={!!errors.role} {...register('role')}>
              {ROLES.map((role) => (
                <option key={role} value={role}>{role}</option>
              ))}
            </Form.Select>
            <Form.Control.Feedback type="invalid">{errors.role?.message}</Form.Control.Feedback>
          </Form.Group>
          <Form.Group className="mb-3" controlId="register-password">
            <Form.Label>Password</Form.Label>
            <Form.Control type="password" autoComplete="new-password" isInvalid={!!errors.password} aria-invalid={!!errors.password} aria-describedby="password-rules" {...register('password')} />
            <Form.Control.Feedback type="invalid">{errors.password?.message}</Form.Control.Feedback>
            <Form.Text id="password-rules">At least {LIMITS.passwordMin} characters, with upper-case and lower-case letters and a digit.</Form.Text>
          </Form.Group>
          <Form.Group className="mb-4" controlId="register-confirm-password">
            <Form.Label>Confirm password</Form.Label>
            <Form.Control type="password" autoComplete="new-password" isInvalid={!!errors.confirmPassword} aria-invalid={!!errors.confirmPassword} {...register('confirmPassword')} />
            <Form.Control.Feedback type="invalid">{errors.confirmPassword?.message}</Form.Control.Feedback>
          </Form.Group>
          <Button type="submit" className="w-100" disabled={isSubmitting}>
            {isSubmitting ? 'Creating account…' : 'Create account'}
          </Button>
        </Form>
        <p className="text-center text-secondary small mt-4 mb-0">
          Already have an account? <Link to="/login">Log in</Link>
        </p>
      </Card.Body>
    </Card>
  )
}
