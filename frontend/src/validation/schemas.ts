import { z } from 'zod'

export const ROLES = ['Musician', 'Producer', 'Studio'] as const
export type RegistrationRole = (typeof ROLES)[number]

export const LIMITS = {
  displayName: 100,
  biography: 2000,
  location: 100,
  trackTitle: 200,
  trackDescription: 2000,
  maxGenres: 10,
  maxInstruments: 10,
  passwordMin: 10,
  passwordMax: 128,
  imageBytes: 5 * 1024 * 1024,
  audioBytes: 20 * 1024 * 1024,
}

const email = z.string().trim().min(1, 'Email is required.').max(256, 'Email is too long.').pipe(z.email('Enter a valid email address.'))

const displayName = z
  .string()
  .trim()
  .min(1, 'Display name is required.')
  .max(LIMITS.displayName, `Display name can be at most ${LIMITS.displayName} characters.`)

export const loginSchema = z.object({
  email: z.string().trim().min(1, 'Email is required.'),
  password: z.string().min(1, 'Password is required.'),
  rememberMe: z.boolean(),
})

export type LoginValues = z.infer<typeof loginSchema>

export const registerSchema = z
  .object({
    email,
    displayName,
    role: z.enum(ROLES, 'Choose Musician, Producer or Studio.'),
    password: z
      .string()
      .min(LIMITS.passwordMin, `Password must be at least ${LIMITS.passwordMin} characters.`)
      .max(LIMITS.passwordMax, `Password can be at most ${LIMITS.passwordMax} characters.`)
      .regex(/[a-z]/, 'Password must contain a lower-case letter.')
      .regex(/[A-Z]/, 'Password must contain an upper-case letter.')
      .regex(/[0-9]/, 'Password must contain a digit.'),
    confirmPassword: z.string().min(1, 'Confirm your password.'),
  })
  .refine((values) => values.password === values.confirmPassword, {
    path: ['confirmPassword'],
    message: 'Passwords do not match.',
  })

export type RegisterValues = z.infer<typeof registerSchema>

const optionalText = (max: number, label: string) => z.string().trim().max(max, `${label} can be at most ${max} characters.`)

export const profileSchema = z.object({
  displayName,
  biography: optionalText(LIMITS.biography, 'Biography'),
  country: optionalText(LIMITS.location, 'Country'),
  city: optionalText(LIMITS.location, 'City'),
  genreIds: z.array(z.number()).max(LIMITS.maxGenres, `Choose at most ${LIMITS.maxGenres} genres.`),
  instrumentIds: z.array(z.number()).max(LIMITS.maxInstruments, `Choose at most ${LIMITS.maxInstruments} instruments.`),
})

export type ProfileValues = z.infer<typeof profileSchema>

export const trackSchema = z.object({
  title: z.string().trim().min(1, 'Title is required.').max(LIMITS.trackTitle, `Title can be at most ${LIMITS.trackTitle} characters.`),
  description: optionalText(LIMITS.trackDescription, 'Description'),
  isDemo: z.boolean(),
})

export type TrackValues = z.infer<typeof trackSchema>

export const IMAGE_ACCEPT = '.jpg,.jpeg,.png,.webp'
export const AUDIO_ACCEPT = '.mp3,.wav,.ogg,.m4a,.flac'

function fileError(file: File, accept: string, maxBytes: number, message: string): string | undefined {
  const extension = file.name.includes('.') ? `.${file.name.split('.').pop()!.toLowerCase()}` : ''
  const allowed = accept.split(',')
  return allowed.includes(extension) && file.size > 0 && file.size <= maxBytes ? undefined : message
}

export const imageFileError = (file: File) =>
  fileError(file, IMAGE_ACCEPT, LIMITS.imageBytes, 'Choose a JPG, PNG or WebP image up to 5 MB.')

export const audioFileError = (file: File) =>
  fileError(file, AUDIO_ACCEPT, LIMITS.audioBytes, 'Choose an MP3, WAV, OGG, M4A or FLAC file up to 20 MB.')
