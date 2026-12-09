import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import { formatRange } from '../api/format'
import type { Booking } from '../api/types'
import { ErrorBox, Spinner, errorText } from '../components/common'

export function MyBookingsPage() {
  const [items, setItems] = useState<Booking[] | null>(null)
  const [includePast, setIncludePast] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(() => {
    api.myBookings(includePast).then(setItems).catch(e => setError(errorText(e)))
  }, [includePast])
  useEffect(load, [load])

  const cancel = async (b: Booking) => {
    if (!confirm(`Скасувати бронювання «${b.resourceName}»?`)) return
    try { await api.cancelBooking(b.id); load() } catch (e) { setError(errorText(e)) }
  }

  const now = Date.now()
  return (
    <>
      <div className="row-between">
        <h1>Мої бронювання</h1>
        <label className="check"><input type="checkbox" checked={includePast} onChange={e => setIncludePast(e.target.checked)} /> показати минулі</label>
      </div>
      <ErrorBox error={error} />
      {!items ? <Spinner /> : items.length === 0 ? (
        <p className="muted">Бронювань немає. <Link to="/">Знайти вільне місце →</Link></p>
      ) : (
        <div className="list">
          {items.map(b => {
            const past = new Date(b.end).getTime() <= now
            return (
              <div key={b.id} className={`card booking ${b.status === 'Cancelled' ? 'booking-cancelled' : ''}`}>
                <div>
                  <h3><Link to={`/resources/${b.resourceId}`}>{b.resourceName}</Link></h3>
                  <p className="muted">{b.locationName}</p>
                  <p>{formatRange(b.start, b.end)}</p>
                  {b.note && <p className="muted small">«{b.note}»</p>}
                </div>
                <div className="booking-side">
                  <span className={`tag ${b.status === 'Active' ? (past ? '' : 'tag-ok') : 'tag-bad'}`}>
                    {b.status === 'Cancelled' ? 'Скасовано' : past ? 'Завершено' : 'Активне'}
                  </span>
                  {b.status === 'Active' && !past && <button className="btn btn-ghost btn-sm" onClick={() => cancel(b)}>Скасувати</button>}
                </div>
              </div>
            )
          })}
        </div>
      )}
    </>
  )
}
