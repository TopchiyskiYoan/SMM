export interface CurrentUser {
  id: string
  email: string
  displayName: string
  role: string
  profilePictureUrl: string | null
}

export interface LookupItem {
  id: number
  name: string
}

export interface Profile {
  userId: string
  displayName: string
  biography: string | null
  country: string | null
  city: string | null
  profilePictureUrl: string | null
  role: string
  isVerified: boolean
  genres: LookupItem[]
  instruments: LookupItem[]
  trackCount: number
  memberSince: string
}

export interface ProfileSummary {
  userId: string
  displayName: string
  city: string | null
  country: string | null
  profilePictureUrl: string | null
  role: string
  genres: string[]
  instruments: string[]
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface Track {
  id: string
  title: string
  description: string | null
  isDemo: boolean
  audioUrl: string
  coverImageUrl: string | null
  createdAt: string
  owner: {
    userId: string
    displayName: string
    profilePictureUrl: string | null
  }
}
