import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import Alert from 'react-bootstrap/Alert'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import Form from 'react-bootstrap/Form'
import { useForm } from 'react-hook-form'
import { useNavigate, useParams } from 'react-router-dom'
import { ApiError } from '../api/client'
import { tracksApi } from '../api/tracks'
import type { Track } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { LoadingSpinner } from '../components/LoadingSpinner'
import { applyServerErrors } from '../utils/applyServerErrors'
import { useLoad } from '../utils/useLoad'
import { usePageTitle } from '../utils/usePageTitle'
import { AUDIO_ACCEPT, audioFileError, IMAGE_ACCEPT, imageFileError, LIMITS, trackSchema, type TrackValues } from '../validation/schemas'
import { ForbiddenPage } from './ForbiddenPage'

export function NewTrackPage() {
  usePageTitle('Upload track')
  return <TrackForm />
}

export function EditTrackPage() {
  usePageTitle('Edit track')
  const { trackId = '' } = useParams()
  const { user } = useAuth()
  const { data: track } = useLoad(() => tracksApi.get(trackId), [trackId])

  if (!track) return <LoadingSpinner />
  if (track.owner.userId !== user?.id) return <ForbiddenPage />

  return <TrackForm track={track} />
}

type FileErrors = { audio?: string; cover?: string }

const FIELDS = ['title', 'description', 'isDemo'] as const

function TrackForm({ track }: { track?: Track }) {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [audio, setAudio] = useState<File | null>(null)
  const [cover, setCover] = useState<File | null>(null)
  const [removeCover, setRemoveCover] = useState(false)
  const [fileErrors, setFileErrors] = useState<FileErrors>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<TrackValues>({
    resolver: zodResolver(trackSchema),
    defaultValues: { title: track?.title ?? '', description: track?.description ?? '', isDemo: track?.isDemo ?? false },
  })

  function checkFiles(): FileErrors {
    const result: FileErrors = {}
    if (!track && !audio) result.audio = 'Choose an audio file.'
    else if (audio) result.audio = audioFileError(audio)
    if (cover) result.cover = imageFileError(cover)
    return result
  }

  async function onSubmit(values: TrackValues) {
    setServerError(null)
    const problems = checkFiles()
    setFileErrors(problems)
    if (problems.audio || problems.cover) return

    try {
      if (track) await tracksApi.update(track.id, values, cover, removeCover)
      else await tracksApi.create(values, audio!, cover)
      navigate(`/profile/${user!.id}`)
    } catch (error) {
      if (!(error instanceof ApiError)) {
        setServerError('Something went wrong. Please try again.')
        return
      }

      const { audio: audioErrors, cover: coverErrors, ...otherErrors } = error.fieldErrors
      setFileErrors({ audio: audioErrors?.join(' '), cover: coverErrors?.join(' ') })
      if ((audioErrors || coverErrors) && Object.keys(otherErrors).length === 0) return

      setServerError(applyServerErrors(new ApiError(error.status, error.message, otherErrors), FIELDS, setError))
    }
  }

  return (
    <div className="mx-auto content-narrow">
      <h1 className="h3 mb-4">{track ? 'Edit track' : 'Upload a track'}</h1>
      <Card className="shadow-sm">
        <Card.Body className="p-4">
          {serverError && <Alert variant="danger">{serverError}</Alert>}
          <Form noValidate onSubmit={handleSubmit(onSubmit)}>
            <Form.Group className="mb-3" controlId="track-title">
              <Form.Label>Title</Form.Label>
              <Form.Control maxLength={LIMITS.trackTitle} isInvalid={!!errors.title} aria-invalid={!!errors.title} {...register('title')} />
              <Form.Control.Feedback type="invalid">{errors.title?.message}</Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="track-description">
              <Form.Label>Description</Form.Label>
              <Form.Control as="textarea" rows={3} maxLength={LIMITS.trackDescription} isInvalid={!!errors.description} aria-invalid={!!errors.description} {...register('description')} />
              <Form.Control.Feedback type="invalid">{errors.description?.message}</Form.Control.Feedback>
            </Form.Group>
            <Form.Check className="mb-3" id="track-demo" label="This is a demo" {...register('isDemo')} />

            {!track && (
              <Form.Group className="mb-3" controlId="track-audio">
                <Form.Label>Audio file</Form.Label>
                <Form.Control type="file" accept={AUDIO_ACCEPT} isInvalid={!!fileErrors.audio} aria-invalid={!!fileErrors.audio} onChange={(e) => setAudio((e.target as HTMLInputElement).files?.[0] ?? null)} />
                <Form.Control.Feedback type="invalid">{fileErrors.audio}</Form.Control.Feedback>
                <Form.Text>MP3, WAV, OGG, M4A or FLAC, up to 20 MB.</Form.Text>
              </Form.Group>
            )}

            {track?.coverImageUrl && (
              <div className="d-flex align-items-center gap-3 mb-3">
                <img src={track.coverImageUrl} alt={`Current cover of ${track.title}`} className="track-cover" />
                <Form.Check id="track-remove-cover" label="Remove the current cover" checked={removeCover} onChange={(e) => setRemoveCover(e.target.checked)} />
              </div>
            )}

            <Form.Group className="mb-4" controlId="track-cover">
              <Form.Label>{track?.coverImageUrl ? 'Replace cover image' : 'Cover image (optional)'}</Form.Label>
              <Form.Control type="file" accept={IMAGE_ACCEPT} isInvalid={!!fileErrors.cover} aria-invalid={!!fileErrors.cover} onChange={(e) => setCover((e.target as HTMLInputElement).files?.[0] ?? null)} />
              <Form.Control.Feedback type="invalid">{fileErrors.cover}</Form.Control.Feedback>
              <Form.Text>JPG, PNG or WebP, up to 5 MB.</Form.Text>
            </Form.Group>

            <div className="d-flex gap-2">
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? 'Saving…' : track ? 'Save changes' : 'Upload track'}
              </Button>
              <Button variant="outline-secondary" onClick={() => navigate(-1)} disabled={isSubmitting}>
                Cancel
              </Button>
            </div>
          </Form>
        </Card.Body>
      </Card>
    </div>
  )
}
