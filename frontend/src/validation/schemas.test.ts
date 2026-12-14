import { describe, expect, it } from 'vitest'
import { audioFileError, imageFileError, loginSchema, profileSchema, registerSchema, trackSchema } from './schemas'

const validRegistration = {
  email: 'alex@example.com',
  displayName: 'Alex',
  role: 'Musician',
  password: 'Str0ngPassw0rd',
  confirmPassword: 'Str0ngPassw0rd',
}

function fieldErrors(result: { success: boolean; error?: { issues: { path: PropertyKey[] }[] } }) {
  return result.error?.issues.map((i) => String(i.path[0])) ?? []
}

describe('registerSchema', () => {
  it('accepts a valid registration', () => {
    expect(registerSchema.safeParse(validRegistration).success).toBe(true)
  })

  it.each([
    ['Short1A', 'too short'],
    ['alllowercase123', 'no upper case'],
    ['ALLUPPERCASE123', 'no lower case'],
    ['NoDigitsInThisOne', 'no digit'],
    [`Aa1${'x'.repeat(126)}`, 'longer than 128'],
  ])('rejects password %s (%s)', (password) => {
    const result = registerSchema.safeParse({ ...validRegistration, password, confirmPassword: password })
    expect(fieldErrors(result)).toContain('password')
  })

  it('accepts a password of exactly 10 characters', () => {
    const password = 'Abcdefgh1x'
    expect(registerSchema.safeParse({ ...validRegistration, password, confirmPassword: password }).success).toBe(true)
  })

  it('rejects a confirmation that does not match', () => {
    const result = registerSchema.safeParse({ ...validRegistration, confirmPassword: 'Str0ngPassw0rd!' })
    expect(fieldErrors(result)).toEqual(['confirmPassword'])
  })

  it.each(['Administrator', 'Moderator', ''])('rejects role %s', (role) => {
    expect(fieldErrors(registerSchema.safeParse({ ...validRegistration, role }))).toContain('role')
  })

  it.each(['not-an-email', ''])('rejects email %s', (email) => {
    expect(fieldErrors(registerSchema.safeParse({ ...validRegistration, email }))).toContain('email')
  })

  it('rejects a blank display name', () => {
    expect(fieldErrors(registerSchema.safeParse({ ...validRegistration, displayName: '   ' }))).toContain('displayName')
  })
})

describe('loginSchema', () => {
  it('requires email and password', () => {
    expect(fieldErrors(loginSchema.safeParse({ email: '', password: '', rememberMe: false }))).toEqual(['email', 'password'])
  })
})

describe('profileSchema', () => {
  const valid = { displayName: 'Alex', biography: '', country: '', city: '', genreIds: [1], instrumentIds: [] }

  it('accepts ten genres and rejects eleven', () => {
    const ten = Array.from({ length: 10 }, (_, i) => i + 1)
    expect(profileSchema.safeParse({ ...valid, genreIds: ten }).success).toBe(true)
    expect(fieldErrors(profileSchema.safeParse({ ...valid, genreIds: [...ten, 11] }))).toContain('genreIds')
  })

  it('rejects a biography over 2000 characters', () => {
    expect(fieldErrors(profileSchema.safeParse({ ...valid, biography: 'x'.repeat(2001) }))).toContain('biography')
  })
})

describe('trackSchema', () => {
  it('requires a title of at most 200 characters', () => {
    expect(fieldErrors(trackSchema.safeParse({ title: ' ', description: '', isDemo: false }))).toContain('title')
    expect(fieldErrors(trackSchema.safeParse({ title: 'x'.repeat(201), description: '', isDemo: false }))).toContain('title')
  })
})

describe('file checks', () => {
  const file = (name: string, size: number) => Object.defineProperty(new File(['x'], name), 'size', { value: size })

  it('accepts allowed images up to 5 MB', () => {
    expect(imageFileError(file('me.PNG', 5 * 1024 * 1024))).toBeUndefined()
    expect(imageFileError(file('me.jpeg', 10))).toBeUndefined()
  })

  it('rejects other image types and oversized images', () => {
    expect(imageFileError(file('me.svg', 10))).toBeDefined()
    expect(imageFileError(file('me.png', 5 * 1024 * 1024 + 1))).toBeDefined()
    expect(imageFileError(file('me.png', 0))).toBeDefined()
  })

  it('accepts allowed audio up to 20 MB and rejects the rest', () => {
    expect(audioFileError(file('song.mp3', 20 * 1024 * 1024))).toBeUndefined()
    expect(audioFileError(file('song.flac', 10))).toBeUndefined()
    expect(audioFileError(file('song.exe', 10))).toBeDefined()
    expect(audioFileError(file('song.wav', 20 * 1024 * 1024 + 1))).toBeDefined()
  })
})
