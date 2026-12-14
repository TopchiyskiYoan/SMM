export function formatDate(value: string) {
  return new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })
}

export function formatLocation(city: string | null, country: string | null) {
  return [city, country].filter(Boolean).join(', ')
}
