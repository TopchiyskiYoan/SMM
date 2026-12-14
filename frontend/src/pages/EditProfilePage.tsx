import { zodResolver } from '@hookform/resolvers/zod'
import { useState, type ChangeEvent } from 'react'
import Alert from 'react-bootstrap/Alert'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import Form from 'react-bootstrap/Form'
import { Controller, useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { lookupsApi } from '../api/lookups'
import { profilesApi } from '../api/profiles'
import type { LookupItem, Profile } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { Avatar } from '../components/Avatar'
import { LoadingSpinner } from '../components/LoadingSpinner'
import { applyServerErrors } from '../utils/applyServerErrors'
import { useLoad } from '../utils/useLoad'
import { usePageTitle } from '../utils/usePageTitle'
import { IMAGE_ACCEPT, imageFileError, LIMITS, profileSchema, type ProfileValues } from '../validation/schemas'

const FIELDS = ['displayName', 'biography', 'country', 'city', 'genreIds', 'instrumentIds'] as const

export function EditProfilePage() {
  usePageTitle('Edit profile')
  const { user } = useAuth()
  const userId = user!.id
  const { data } = useLoad(
    () => Promise.all([profilesApi.get(userId), lookupsApi.genres(), lookupsApi.instruments()]),
    [userId],
  )

  if (!data) return <LoadingSpinner />

  const [profile, genres, instruments] = data
  return <EditProfileForm profile={profile} genres={genres} instruments={instruments} />
}

interface EditProfileFormProps {
  profile: Profile
  genres: LookupItem[]
  instruments: LookupItem[]
}

function EditProfileForm({ profile, genres, instruments }: EditProfileFormProps) {
  const { refreshUser } = useAuth()
  const navigate = useNavigate()
  const [serverError, setServerError] = useState<string | null>(null)
  const {
    register,
    control,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ProfileValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: {
      displayName: profile.displayName,
      biography: profile.biography ?? '',
      country: profile.country ?? '',
      city: profile.city ?? '',
      genreIds: profile.genres.map((g) => g.id),
      instrumentIds: profile.instruments.map((i) => i.id),
    },
  })

  async function onSubmit(values: ProfileValues) {
    setServerError(null)
    try {
      await profilesApi.update(values)
      await refreshUser()
      navigate(`/profile/${profile.userId}`)
    } catch (error) {
      setServerError(applyServerErrors(error, FIELDS, setError))
    }
  }

  return (
    <div className="mx-auto content-narrow">
      <div className="d-flex justify-content-between align-items-center mb-4">
        <h1 className="h3 mb-0">Edit profile</h1>
        <Link to={`/profile/${profile.userId}`}>View profile</Link>
      </div>

      <PictureEditor profile={profile} />

      <Card className="shadow-sm">
        <Card.Body className="p-4">
          {serverError && <Alert variant="danger">{serverError}</Alert>}
          <Form noValidate onSubmit={handleSubmit(onSubmit)}>
            <Form.Group className="mb-3" controlId="profile-display-name">
              <Form.Label>Display name</Form.Label>
              <Form.Control maxLength={LIMITS.displayName} isInvalid={!!errors.displayName} aria-invalid={!!errors.displayName} {...register('displayName')} />
              <Form.Control.Feedback type="invalid">{errors.displayName?.message}</Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="profile-biography">
              <Form.Label>Biography</Form.Label>
              <Form.Control as="textarea" rows={4} maxLength={LIMITS.biography} isInvalid={!!errors.biography} aria-invalid={!!errors.biography} {...register('biography')} />
              <Form.Control.Feedback type="invalid">{errors.biography?.message}</Form.Control.Feedback>
            </Form.Group>
            <div className="row g-3 mb-3">
              <Form.Group className="col-md-6" controlId="profile-country">
                <Form.Label>Country</Form.Label>
                <Form.Control maxLength={LIMITS.location} isInvalid={!!errors.country} aria-invalid={!!errors.country} {...register('country')} />
                <Form.Control.Feedback type="invalid">{errors.country?.message}</Form.Control.Feedback>
              </Form.Group>
              <Form.Group className="col-md-6" controlId="profile-city">
                <Form.Label>City</Form.Label>
                <Form.Control maxLength={LIMITS.location} isInvalid={!!errors.city} aria-invalid={!!errors.city} {...register('city')} />
                <Form.Control.Feedback type="invalid">{errors.city?.message}</Form.Control.Feedback>
              </Form.Group>
            </div>

            <Controller
              control={control}
              name="genreIds"
              render={({ field, fieldState }) => (
                <TagPicker legend="Genres" items={genres} max={LIMITS.maxGenres} value={field.value} onChange={field.onChange} error={fieldState.error?.message} />
              )}
            />
            <Controller
              control={control}
              name="instrumentIds"
              render={({ field, fieldState }) => (
                <TagPicker legend="Instruments" items={instruments} max={LIMITS.maxInstruments} value={field.value} onChange={field.onChange} error={fieldState.error?.message} />
              )}
            />

            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Saving…' : 'Save profile'}
            </Button>
          </Form>
        </Card.Body>
      </Card>
    </div>
  )
}

interface TagPickerProps {
  legend: string
  items: LookupItem[]
  max: number
  value: number[]
  onChange: (value: number[]) => void
  error?: string
}

function TagPicker({ legend, items, max, value, onChange, error }: TagPickerProps) {
  const limitReached = value.length >= max

  function toggle(id: number) {
    onChange(value.includes(id) ? value.filter((v) => v !== id) : [...value, id])
  }

  return (
    <fieldset className="mb-4">
      <legend className="form-label fs-6 mb-2">
        {legend} <span className="text-secondary small">({value.length}/{max})</span>
      </legend>
      <div className="d-flex flex-wrap gap-2">
        {items.map((item) => {
          const checked = value.includes(item.id)
          const id = `${legend.toLowerCase()}-${item.id}`
          return (
            <span key={item.id}>
              <input type="checkbox" className="btn-check" id={id} checked={checked} disabled={!checked && limitReached} onChange={() => toggle(item.id)} />
              <label className="btn btn-sm btn-outline-primary rounded-pill" htmlFor={id}>
                {item.name}
              </label>
            </span>
          )
        })}
      </div>
      {error && <div className="invalid-feedback d-block">{error}</div>}
    </fieldset>
  )
}

function PictureEditor({ profile }: { profile: Profile }) {
  const { refreshUser } = useAuth()
  const [pictureUrl, setPictureUrl] = useState(profile.profilePictureUrl)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function run(action: () => Promise<string | null>) {
    setBusy(true)
    setError(null)
    try {
      setPictureUrl(await action())
      await refreshUser()
    } catch (reason) {
      const fieldMessage = reason instanceof ApiError ? Object.values(reason.fieldErrors).flat()[0] : undefined
      setError(fieldMessage ?? (reason instanceof ApiError ? reason.message : 'The picture could not be saved.'))
    } finally {
      setBusy(false)
    }
  }

  function handleFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    const fileError = imageFileError(file)
    if (fileError) {
      setError(fileError)
      return
    }

    void run(async () => (await profilesApi.setPicture(file)).profilePictureUrl)
  }

  return (
    <Card className="shadow-sm mb-4">
      <Card.Body className="d-flex flex-column flex-sm-row align-items-sm-center gap-3">
        <Avatar name={profile.displayName} url={pictureUrl} size={88} />
        <div className="flex-grow-1">
          <Form.Group controlId="profile-picture">
            <Form.Label>Upload a new picture</Form.Label>
            <Form.Control type="file" accept={IMAGE_ACCEPT} onChange={handleFile} disabled={busy} />
            <Form.Text>JPG, PNG or WebP, up to 5 MB.</Form.Text>
          </Form.Group>
          {error && <div className="text-danger small mt-2">{error}</div>}
        </div>
        {pictureUrl && (
          <Button variant="outline-danger" size="sm" disabled={busy} onClick={() => run(async () => (await profilesApi.removePicture(), null))}>
            Remove picture
          </Button>
        )}
      </Card.Body>
    </Card>
  )
}
