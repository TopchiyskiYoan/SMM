import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ApiError } from '../api/client'

/** Copies server validation errors onto matching form fields; returns a message for anything left over. */
export function applyServerErrors<T extends FieldValues>(error: unknown, fields: readonly Path<T>[], setError: UseFormSetError<T>): string | null {
  if (!(error instanceof ApiError)) return 'Something went wrong. Please try again.'

  const unmatched: string[] = []
  for (const [key, messages] of Object.entries(error.fieldErrors)) {
    if ((fields as readonly string[]).includes(key)) setError(key as Path<T>, { type: 'server', message: messages.join(' ') })
    else unmatched.push(...messages)
  }

  if (unmatched.length > 0) return unmatched.join(' ')
  return Object.keys(error.fieldErrors).length > 0 ? null : error.message
}
