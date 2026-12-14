import { useState, type FormEvent } from 'react'
import Button from 'react-bootstrap/Button'
import Card from 'react-bootstrap/Card'
import Col from 'react-bootstrap/Col'
import Form from 'react-bootstrap/Form'
import Row from 'react-bootstrap/Row'
import { Link, useSearchParams } from 'react-router-dom'
import { lookupsApi } from '../api/lookups'
import { profilesApi, type ProfileSearchParams } from '../api/profiles'
import type { LookupItem } from '../api/types'
import { Avatar } from '../components/Avatar'
import { LoadingSpinner } from '../components/LoadingSpinner'
import { RoleBadge } from '../components/RoleBadge'
import { formatLocation } from '../utils/format'
import { useLoad } from '../utils/useLoad'
import { usePageTitle } from '../utils/usePageTitle'
import { ROLES } from '../validation/schemas'

const FILTER_KEYS = ['query', 'genreId', 'instrumentId', 'city', 'role'] as const
type Filters = Record<(typeof FILTER_KEYS)[number], string>

function filtersFrom(params: URLSearchParams): Filters {
  return Object.fromEntries(FILTER_KEYS.map((key) => [key, params.get(key) ?? ''])) as Filters
}

export function SearchPage() {
  usePageTitle('Find musicians')
  const [params, setParams] = useSearchParams()
  const { data: lookups } = useLoad(() => Promise.all([lookupsApi.genres(), lookupsApi.instruments()]), [])
  const searchKey = params.toString()
  const { data: results } = useLoad(() => {
    const request: ProfileSearchParams = Object.fromEntries(params.entries())
    return profilesApi.search(request)
  }, [searchKey])

  function applyFilters(filters: Filters) {
    const next = new URLSearchParams()
    FILTER_KEYS.forEach((key) => {
      const value = filters[key].trim()
      if (value) next.set(key, value)
    })
    setParams(next)
  }

  function goToPage(page: number) {
    const next = new URLSearchParams(params)
    if (page > 1) next.set('page', String(page))
    else next.delete('page')
    setParams(next)
  }

  const totalPages = results ? Math.max(1, Math.ceil(results.totalCount / results.pageSize)) : 1

  return (
    <div>
      <h1 className="h3 mb-4">Find musicians</h1>

      <SearchFilters key={searchKey} initial={filtersFrom(params)} genres={lookups?.[0] ?? []} instruments={lookups?.[1] ?? []} onSearch={applyFilters} />

      {!results ? (
        <LoadingSpinner />
      ) : results.items.length === 0 ? (
        <p className="text-secondary">No musicians match your search.</p>
      ) : (
        <>
          <p className="text-secondary small">
            {results.totalCount} {results.totalCount === 1 ? 'musician' : 'musicians'} found
          </p>
          <Row xs={1} md={2} lg={3} className="g-3 mb-4">
            {results.items.map((profile) => (
              <Col key={profile.userId}>
                <Card as={Link} to={`/profile/${profile.userId}`} className="h-100 shadow-sm text-decoration-none action-card">
                  <Card.Body className="d-flex gap-3">
                    <Avatar name={profile.displayName} url={profile.profilePictureUrl} size={56} />
                    <div className="min-w-0">
                      <div className="d-flex align-items-center gap-2 flex-wrap">
                        <span className="fw-semibold text-body">{profile.displayName}</span>
                        <RoleBadge role={profile.role} />
                      </div>
                      <div className="small text-secondary">{formatLocation(profile.city, profile.country)}</div>
                      <div className="small text-body mt-1">{[...profile.genres, ...profile.instruments].join(' · ')}</div>
                    </div>
                  </Card.Body>
                </Card>
              </Col>
            ))}
          </Row>
        </>
      )}

      {results && results.totalCount > 0 && (
        <div className="d-flex justify-content-center align-items-center gap-3">
          <Button variant="outline-secondary" disabled={results.page <= 1} onClick={() => goToPage(results.page - 1)}>
            Previous
          </Button>
          <span className="text-secondary small">
            Page {results.page} of {totalPages}
          </span>
          <Button variant="outline-secondary" disabled={results.page >= totalPages} onClick={() => goToPage(results.page + 1)}>
            Next
          </Button>
        </div>
      )}
    </div>
  )
}

interface SearchFiltersProps {
  initial: Filters
  genres: LookupItem[]
  instruments: LookupItem[]
  onSearch: (filters: Filters) => void
}

function SearchFilters({ initial, genres, instruments, onSearch }: SearchFiltersProps) {
  const [filters, setFilters] = useState(initial)
  const set = (key: keyof Filters) => (event: { target: { value: string } }) => setFilters((f) => ({ ...f, [key]: event.target.value }))

  function submit(event: FormEvent) {
    event.preventDefault()
    onSearch(filters)
  }

  return (
    <Card className="shadow-sm mb-4">
      <Card.Body>
        <Form onSubmit={submit}>
          <Row className="g-3 align-items-end">
            <Form.Group as={Col} md={4} controlId="search-query">
              <Form.Label>Name</Form.Label>
              <Form.Control value={filters.query} onChange={set('query')} maxLength={100} placeholder="Search by name" />
            </Form.Group>
            <Form.Group as={Col} md={4} controlId="search-genre">
              <Form.Label>Genre</Form.Label>
              <Form.Select value={filters.genreId} onChange={set('genreId')}>
                <option value="">Any genre</option>
                {genres.map((g) => <option key={g.id} value={g.id}>{g.name}</option>)}
              </Form.Select>
            </Form.Group>
            <Form.Group as={Col} md={4} controlId="search-instrument">
              <Form.Label>Instrument</Form.Label>
              <Form.Select value={filters.instrumentId} onChange={set('instrumentId')}>
                <option value="">Any instrument</option>
                {instruments.map((i) => <option key={i.id} value={i.id}>{i.name}</option>)}
              </Form.Select>
            </Form.Group>
            <Form.Group as={Col} md={4} controlId="search-city">
              <Form.Label>City</Form.Label>
              <Form.Control value={filters.city} onChange={set('city')} maxLength={100} />
            </Form.Group>
            <Form.Group as={Col} md={4} controlId="search-role">
              <Form.Label>Role</Form.Label>
              <Form.Select value={filters.role} onChange={set('role')}>
                <option value="">Any role</option>
                {ROLES.map((role) => <option key={role} value={role}>{role}</option>)}
              </Form.Select>
            </Form.Group>
            <Col md={4}>
              <Button type="submit" className="w-100">Search</Button>
            </Col>
          </Row>
        </Form>
      </Card.Body>
    </Card>
  )
}
