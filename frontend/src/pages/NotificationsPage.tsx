import { useEffect, useState } from 'react'
import { api } from '../api/client'
import { formatRange } from '../api/format'
import type { AppNotification } from '../api/types'
import { ErrorBox, Spinner, errorText } from '../components/common'

const typeLabel: Record<AppNotification['type'], string> = {
  BookingCreated: 'Бронювання підтверджено',
  BookingCancelled: 'Бронювання скасовано',
}

export function NotificationsPage() {
  const [items, setItems] = useState<AppNotification[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => { api.myNotifications().then(setItems).catch(e => setError(errorText(e))) }, [])

  return (
    <>
      <h1>Сповіщення</h1>
      <ErrorBox error={error} />
      {!items && !error && <Spinner />}
      {items?.length === 0 && <p className="muted">Сповіщень поки немає.</p>}
      <div className="list">
        {items?.map(n => (
          <div key={n.id} className="card booking">
            <div>
              <h3>{typeLabel[n.type]}</h3>
              <p>{n.resourceName} <span className="muted">· {n.locationName}</span></p>
              <p className="muted">{formatRange(n.start, n.end)}</p>
            </div>
            <div className="booking-side">
              <span className={`tag ${n.type === 'BookingCreated' ? 'tag-ok' : 'tag-bad'}`}>
                {new Date(n.createdAt).toLocaleString('uk-UA', { dateStyle: 'short', timeStyle: 'short' })}
              </span>
            </div>
          </div>
        ))}
      </div>
    </>
  )
}
