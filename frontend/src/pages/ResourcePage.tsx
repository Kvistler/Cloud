import { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '../api/client'
import { formatDate, formatTime, nextDays, resourceTypeLabel } from '../api/format'
import type { Availability, LocationDetails, Resource, Slot } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { ErrorBox, Spinner, errorText } from '../components/common'

export function ResourcePage() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const days = nextDays(14)

  const [resource, setResource] = useState<Resource | null>(null)
  const [location, setLocation] = useState<LocationDetails | null>(null)
  const [date, setDate] = useState(days[0])
  const [availability, setAvailability] = useState<Availability | null>(null)
  const [selection, setSelection] = useState<{ from: number; to: number } | null>(null)
  const [note, setNote] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!id) return
    api.resource(id)
      .then(r => { setResource(r); return api.location(r.locationId) })
      .then(setLocation)
      .catch(e => setError(errorText(e)))
  }, [id])

  const loadSlots = useCallback(() => {
    if (!id) return
    setAvailability(null)
    api.availability(id, date).then(setAvailability).catch(e => setError(errorText(e)))
  }, [id, date])

  useEffect(() => { setSelection(null); loadSlots() }, [loadSlots])

  const slots = availability?.slots ?? []
  const tz = availability?.timeZoneId ?? location?.timeZoneId ?? 'Europe/Kyiv'
  const selectable = (s: Slot) => s.isFree && !s.isPast

  // Перший клік — початок, другий — кінець діапазону (усі слоти між ними мають бути вільні).
  const onSlotClick = (i: number) => {
    setSuccess(null); setError(null)
    if (!selectable(slots[i])) return
    if (!selection || selection.from !== selection.to || i < selection.from) { setSelection({ from: i, to: i }); return }
    const range = slots.slice(selection.from, i + 1)
    setSelection(range.every(selectable) ? { from: selection.from, to: i } : { from: i, to: i })
  }

  const book = async () => {
    if (!selection || !id) return
    if (!user) { navigate('/login', { state: { from: `/resources/${id}` } }); return }
    setBusy(true); setError(null)
    try {
      const b = await api.createBooking(id, slots[selection.from].start, slots[selection.to].end, note)
      setSuccess(`Заброньовано: ${formatDate(b.start, tz)}, ${formatTime(b.start, tz)}–${formatTime(b.end, tz)}`)
      setSelection(null); setNote('')
      loadSlots()
    } catch (e) {
      setError(errorText(e))
      loadSlots()
    } finally { setBusy(false) }
  }

  if (!resource) return error ? <ErrorBox error={error} /> : <Spinner />

  return (
    <>
      <p><Link to={`/locations/${resource.locationId}`}>← {location?.name ?? 'Локація'}</Link></p>
      <div className="resource-head">
        <div>
          <span className={`tag tag-${resource.type}`}>{resourceTypeLabel[resource.type]}</span>
          <h1>{resource.name}</h1>
          <p className="muted">{resource.description || 'Без опису'} · до {resource.capacity} осіб</p>
        </div>
      </div>

      <div className="day-picker">
        {days.map(d => (
          <button key={d} className={`day ${d === date ? 'day-active' : ''}`} onClick={() => setDate(d)}>
            {formatDate(`${d}T12:00:00`)}
          </button>
        ))}
      </div>

      <div className="card">
        <div className="slots-head">
          <h2>Вільний час</h2>
          <span className="muted small">Час локації: {tz}. Клікніть початок і кінець.</span>
        </div>
        {!availability ? <Spinner /> : slots.length === 0 ? <p className="muted">У цей день локація не працює.</p> : (
          <div className="slots">
            {slots.map((s, i) => {
              const selected = selection && i >= selection.from && i <= selection.to
              const cls = s.isMine ? 'slot-mine' : !s.isFree ? 'slot-busy' : s.isPast ? 'slot-past' : 'slot-free'
              return (
                <button key={s.start} className={`slot ${cls} ${selected ? 'slot-selected' : ''}`}
                        disabled={!selectable(s)} onClick={() => onSlotClick(i)}
                        title={s.isMine ? 'Ваше бронювання' : s.isFree ? 'Вільно' : 'Зайнято'}>
                  {formatTime(s.start, tz)}
                </button>
              )
            })}
          </div>
        )}
        <div className="legend small muted">
          <span><i className="dot slot-free" />вільно</span>
          <span><i className="dot slot-busy" />зайнято</span>
          <span><i className="dot slot-mine" />ваше</span>
        </div>

        {selection && (
          <div className="booking-bar">
            <div>
              <strong>{formatTime(slots[selection.from].start, tz)}–{formatTime(slots[selection.to].end, tz)}</strong>
              <span className="muted"> · {selection.to - selection.from + 1} год</span>
            </div>
            <input placeholder="Примітка (необов'язково)" value={note} maxLength={300} onChange={e => setNote(e.target.value)} />
            <button className="btn btn-primary" onClick={book} disabled={busy}>
              {user ? (busy ? 'Бронюємо…' : 'Забронювати') : 'Увійдіть, щоб забронювати'}
            </button>
          </div>
        )}
        <ErrorBox error={error} />
        {success && <div className="alert alert-success">{success} · <Link to="/my">Мої бронювання</Link></div>}
      </div>
    </>
  )
}
