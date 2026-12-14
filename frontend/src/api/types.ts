export type ResourceType = 'Desk' | 'MeetingRoom'
export type BookingStatus = 'Active' | 'Cancelled'

export interface User {
  id: string
  email: string
  displayName: string
  roles: string[]
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: User
}

export interface Location {
  id: string
  name: string
  address: string
  timeZoneId: string
  openFrom: string
  openTo: string
  resourceCount: number
}

export interface Resource {
  id: string
  locationId: string
  name: string
  type: ResourceType
  capacity: number
  description: string | null
  isActive: boolean
}

export interface LocationDetails extends Omit<Location, 'resourceCount'> {
  resources: Resource[]
}

export interface Slot {
  start: string
  end: string
  isFree: boolean
  isMine: boolean
  isPast: boolean
}

export interface Availability {
  resourceId: string
  date: string
  timeZoneId: string
  slotMinutes: number
  slots: Slot[]
}

export interface Booking {
  id: string
  resourceId: string
  resourceName: string
  locationName: string
  userId: string
  userEmail: string
  start: string
  end: string
  status: BookingStatus
  note: string | null
  createdAt: string
}

export interface AppNotification {
  id: string
  type: 'BookingCreated' | 'BookingCancelled'
  bookingId: string
  userEmail: string
  resourceName: string
  locationName: string
  start: string
  end: string
  createdAt: string
}
