import type {
  AppNotification, AuthResponse, Availability, Booking, Location, LocationDetails, Resource, ResourceType, User,
} from './types'

const BASE = import.meta.env.VITE_API_URL ?? ''
const TOKEN_KEY = 'slotbook.token'

export class ApiError extends Error {
  status: number
  fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

export const tokenStore = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (t: string) => localStorage.setItem(TOKEN_KEY, t),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

let onUnauthorized: () => void = () => {}
export const setUnauthorizedHandler = (fn: () => void) => { onUnauthorized = fn }

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  const res = await fetch(`${BASE}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (res.status === 401 && token) onUnauthorized()

  if (!res.ok) {
    // ASP.NET Core повертає помилки у форматі ProblemDetails (RFC 9457)
    let message = `Помилка ${res.status}`
    let fieldErrors: Record<string, string[]> = {}
    try {
      const problem = await res.json()
      fieldErrors = problem.errors ?? {}
      const first = Object.values(fieldErrors).flat()[0]
      message = problem.detail ?? first ?? problem.title ?? message
    } catch { /* тіло не JSON */ }
    if (res.status === 403) message = 'Недостатньо прав.'
    throw new ApiError(res.status, message, fieldErrors)
  }

  if (res.status === 204) return undefined as T
  return res.json() as Promise<T>
}

export const api = {
  register: (email: string, password: string, displayName: string) =>
    request<AuthResponse>('POST', '/api/auth/register', { email, password, displayName }),
  login: (email: string, password: string) =>
    request<AuthResponse>('POST', '/api/auth/login', { email, password }),
  me: () => request<User>('GET', '/api/auth/me'),

  locations: () => request<Location[]>('GET', '/api/locations'),
  location: (id: string) => request<LocationDetails>('GET', `/api/locations/${id}`),
  createLocation: (data: { name: string; address: string; timeZoneId: string; openFrom: string; openTo: string }) =>
    request<Location>('POST', '/api/locations', data),
  deleteLocation: (id: string) => request<void>('DELETE', `/api/locations/${id}`),

  resource: (id: string) => request<Resource>('GET', `/api/resources/${id}`),
  createResource: (locationId: string, data: { name: string; type: ResourceType; capacity: number; description: string }) =>
    request<Resource>('POST', `/api/locations/${locationId}/resources`, data),
  deleteResource: (id: string) => request<void>('DELETE', `/api/resources/${id}`),

  availability: (resourceId: string, date: string) =>
    request<Availability>('GET', `/api/resources/${resourceId}/availability?date=${date}`),

  myBookings: (includePast = false) => request<Booking[]>('GET', `/api/bookings/my?includePast=${includePast}`),
  allBookings: () => request<Booking[]>('GET', '/api/bookings'),
  createBooking: (resourceId: string, start: string, end: string, note: string) =>
    request<Booking>('POST', '/api/bookings', { resourceId, start, end, note }),
  cancelBooking: (id: string) => request<void>('POST', `/api/bookings/${id}/cancel`),

  myNotifications: () => request<AppNotification[]>('GET', '/api/notifications/my'),
}
