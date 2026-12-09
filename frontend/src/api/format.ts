// Час завжди показуємо в часовому поясі локації, а не браузера.
export const formatTime = (iso: string, timeZone: string) =>
  new Intl.DateTimeFormat('uk-UA', { hour: '2-digit', minute: '2-digit', timeZone }).format(new Date(iso))

export const formatDate = (iso: string, timeZone?: string) =>
  new Intl.DateTimeFormat('uk-UA', { weekday: 'short', day: 'numeric', month: 'long', timeZone }).format(new Date(iso))

export const formatRange = (start: string, end: string, timeZone?: string) => {
  const tz = timeZone ?? Intl.DateTimeFormat().resolvedOptions().timeZone
  return `${formatDate(start, tz)}, ${formatTime(start, tz)}–${formatTime(end, tz)}`
}

/** "08:00:00" → "08:00" */
export const shortTime = (t: string) => t.slice(0, 5)

/** Наступні N днів у форматі yyyy-MM-dd (за локальним календарем користувача). */
export function nextDays(n: number): string[] {
  const out: string[] = []
  const d = new Date()
  for (let i = 0; i < n; i++) {
    const x = new Date(d.getFullYear(), d.getMonth(), d.getDate() + i)
    out.push(`${x.getFullYear()}-${String(x.getMonth() + 1).padStart(2, '0')}-${String(x.getDate()).padStart(2, '0')}`)
  }
  return out
}

export const resourceTypeLabel = { Desk: 'Робоче місце', MeetingRoom: 'Переговорна' } as const
