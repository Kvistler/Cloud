import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../api/client'
import { resourceTypeLabel, shortTime } from '../api/format'
import type { Location, LocationDetails } from '../api/types'
import { ErrorBox, Spinner, errorText } from '../components/common'

export function LocationsPage() {
  const [items, setItems] = useState<Location[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => { api.locations().then(setItems).catch(e => setError(errorText(e))) }, [])

  return (
    <>
      <section className="hero">
        <h1>Забронюйте робоче місце або переговорну</h1>
        <p className="muted">Оберіть локацію, ресурс і вільний час — бронювання підтверджується миттєво.</p>
      </section>
      <ErrorBox error={error} />
      {!items && !error && <Spinner />}
      {items?.length === 0 && <p className="muted">Локацій поки немає.</p>}
      <div className="grid">
        {items?.map(l => (
          <Link key={l.id} to={`/locations/${l.id}`} className="card card-link">
            <h2>{l.name}</h2>
            <p className="muted">{l.address || '—'}</p>
            <div className="meta">
              <span className="tag">🕘 {shortTime(l.openFrom)}–{shortTime(l.openTo)}</span>
              <span className="tag">{l.resourceCount} ресурсів</span>
            </div>
          </Link>
        ))}
      </div>
    </>
  )
}

export function LocationPage() {
  const { id } = useParams()
  const [loc, setLoc] = useState<LocationDetails | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => { if (id) api.location(id).then(setLoc).catch(e => setError(errorText(e))) }, [id])

  if (error) return <ErrorBox error={error} />
  if (!loc) return <Spinner />

  const active = loc.resources.filter(r => r.isActive)
  return (
    <>
      <p><Link to="/">← Усі локації</Link></p>
      <h1>{loc.name}</h1>
      <p className="muted">{loc.address} · працює {shortTime(loc.openFrom)}–{shortTime(loc.openTo)} ({loc.timeZoneId})</p>
      {active.length === 0 && <p className="muted">У цій локації ще немає доступних ресурсів.</p>}
      <div className="grid">
        {active.map(r => (
          <Link key={r.id} to={`/resources/${r.id}`} className="card card-link">
            <span className={`tag tag-${r.type}`}>{resourceTypeLabel[r.type]}</span>
            <h2>{r.name}</h2>
            <p className="muted">{r.description || 'Без опису'}</p>
            <div className="meta"><span className="tag">👤 до {r.capacity}</span></div>
          </Link>
        ))}
      </div>
    </>
  )
}
