interface AvatarProps {
  name: string
  url: string | null
  size?: number
}

export function Avatar({ name, url, size = 40 }: AvatarProps) {
  const style = { width: size, height: size, fontSize: size * 0.4 }

  if (url) {
    return <img src={url} alt={`${name}'s profile picture`} className="avatar" style={style} />
  }

  const initials = name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]!.toUpperCase())
    .join('')

  return (
    <span className="avatar avatar-initials" style={style} aria-hidden="true">
      {initials || '?'}
    </span>
  )
}
