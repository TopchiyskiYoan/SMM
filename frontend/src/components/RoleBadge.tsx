import Badge from 'react-bootstrap/Badge'

const variants: Record<string, string> = {
  Musician: 'primary',
  Producer: 'info',
  Studio: 'warning',
  Administrator: 'dark',
}

export function RoleBadge({ role }: { role: string }) {
  return (
    <Badge bg={variants[role] ?? 'secondary'} className="text-uppercase fw-semibold">
      {role}
    </Badge>
  )
}
