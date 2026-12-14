import Badge from 'react-bootstrap/Badge'
import Card from 'react-bootstrap/Card'
import type { ReactNode } from 'react'
import type { Track } from '../api/types'
import { formatDate } from '../utils/format'

export function TrackCard({ track, actions }: { track: Track; actions?: ReactNode }) {
  return (
    <Card className="track-card shadow-sm">
      <Card.Body className="d-flex gap-3">
        {track.coverImageUrl ? (
          <img src={track.coverImageUrl} alt={`Cover of ${track.title}`} className="track-cover" />
        ) : (
          <div className="track-cover track-cover-placeholder" aria-hidden="true">
            ♪
          </div>
        )}
        <div className="flex-grow-1 min-w-0">
          <div className="d-flex flex-wrap align-items-center gap-2">
            <h3 className="h6 mb-0 text-truncate">{track.title}</h3>
            {track.isDemo && <Badge bg="secondary">Demo</Badge>}
          </div>
          <div className="small text-secondary mb-2">{formatDate(track.createdAt)}</div>
          {track.description && <p className="small mb-2 text-pre-line">{track.description}</p>}
          <audio controls preload="none" src={track.audioUrl} className="w-100" aria-label={`Play ${track.title}`} />
        </div>
        {actions && <div className="d-flex flex-column gap-2">{actions}</div>}
      </Card.Body>
    </Card>
  )
}
