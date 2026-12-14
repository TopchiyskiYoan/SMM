import { useState } from 'react'
import Alert from 'react-bootstrap/Alert'
import Badge from 'react-bootstrap/Badge'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../api/client'
import { profilesApi } from '../api/profiles'
import { tracksApi } from '../api/tracks'
import type { Track } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { Avatar } from '../components/Avatar'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { LoadingSpinner } from '../components/LoadingSpinner'
import { RoleBadge } from '../components/RoleBadge'
import { TrackCard } from '../components/TrackCard'
import { formatDate, formatLocation } from '../utils/format'
import { useLoad } from '../utils/useLoad'
import { usePageTitle } from '../utils/usePageTitle'

export function ProfilePage() {
  const { userId = '' } = useParams()
  const { user } = useAuth()
  const { data } = useLoad(() => Promise.all([profilesApi.get(userId), tracksApi.byUser(userId)]), [userId])
  const [removedIds, setRemovedIds] = useState<string[]>([])
  const [pendingDelete, setPendingDelete] = useState<Track | null>(null)
  const [deleting, setDeleting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  usePageTitle(data?.[0].displayName ?? 'Profile')

  if (!data) return <LoadingSpinner />

  const [profile, allTracks] = data
  const tracks = allTracks.filter((t) => !removedIds.includes(t.id))
  const isOwn = user?.id === profile.userId
  const canDelete = isOwn || user?.role === 'Administrator'
  const location = formatLocation(profile.city, profile.country)

  async function confirmDelete() {
    if (!pendingDelete) return
    setDeleting(true)
    setError(null)
    try {
      await tracksApi.remove(pendingDelete.id)
      setRemovedIds((ids) => [...ids, pendingDelete.id])
      setPendingDelete(null)
    } catch (reason) {
      setError(reason instanceof ApiError ? reason.message : 'The track could not be deleted.')
      setPendingDelete(null)
    } finally {
      setDeleting(false)
    }
  }

  return (
    <div className="profile-page">
      <Card className="profile-header shadow-sm mb-4">
        <Card.Body className="d-flex flex-column flex-md-row gap-4 align-items-md-center">
          <Avatar name={profile.displayName} url={profile.profilePictureUrl} size={112} />
          <div className="flex-grow-1">
            <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
              <h1 className="h3 mb-0">{profile.displayName}</h1>
              <RoleBadge role={profile.role} />
              {profile.isVerified && <Badge bg="success">Verified</Badge>}
            </div>
            <div className="text-secondary small">
              {location && <span>{location}</span>}
              {location && ' · '}
              <span>Member since {formatDate(profile.memberSince)}</span>
            </div>
          </div>
          {isOwn && (
            <div className="d-flex gap-2">
              <Link to="/profile/edit" className="btn btn-outline-primary">Edit profile</Link>
              <Link to="/tracks/new" className="btn btn-primary">Upload track</Link>
            </div>
          )}
        </Card.Body>
      </Card>

      <div className="row g-4">
        <aside className="col-lg-4">
          <Card className="shadow-sm">
            <Card.Body>
              <h2 className="h6 text-uppercase text-secondary">About</h2>
              {profile.biography ? <p className="text-pre-line">{profile.biography}</p> : <p className="text-secondary">No biography yet.</p>}
              <h2 className="h6 text-uppercase text-secondary mt-4">Genres</h2>
              <TagList items={profile.genres.map((g) => g.name)} empty="No genres yet." />
              <h2 className="h6 text-uppercase text-secondary mt-4">Instruments</h2>
              <TagList items={profile.instruments.map((i) => i.name)} empty="No instruments yet." />
            </Card.Body>
          </Card>
        </aside>

        <section className="col-lg-8">
          <h2 className="h5 mb-3">Tracks</h2>
          {error && <Alert variant="danger">{error}</Alert>}
          {tracks.length === 0 ? (
            <p className="text-secondary">No tracks yet.</p>
          ) : (
            <div className="d-flex flex-column gap-3">
              {tracks.map((track) => (
                <TrackCard
                  key={track.id}
                  track={track}
                  actions={
                    canDelete && (
                      <>
                        {isOwn && (
                          <Link to={`/tracks/${track.id}/edit`} className="btn btn-sm btn-outline-secondary" aria-label={`Edit ${track.title}`}>
                            Edit
                          </Link>
                        )}
                        <Button size="sm" variant="outline-danger" onClick={() => setPendingDelete(track)} aria-label={`Delete ${track.title}`}>
                          Delete
                        </Button>
                      </>
                    )
                  }
                />
              ))}
            </div>
          )}
        </section>
      </div>

      <ConfirmDialog
        show={pendingDelete !== null}
        title="Delete track"
        message={`Delete "${pendingDelete?.title ?? ''}"? This cannot be undone.`}
        confirmLabel="Delete"
        busy={deleting}
        onConfirm={confirmDelete}
        onCancel={() => setPendingDelete(null)}
      />
    </div>
  )
}

function TagList({ items, empty }: { items: string[]; empty: string }) {
  if (items.length === 0) return <p className="text-secondary mb-0">{empty}</p>
  return (
    <div className="d-flex flex-wrap gap-2">
      {items.map((item) => (
        <Badge key={item} bg="light" text="dark" className="tag">
          {item}
        </Badge>
      ))}
    </div>
  )
}
