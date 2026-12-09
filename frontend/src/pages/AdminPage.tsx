import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { api } from '../api/client'
import { formatRange, resourceTypeLabel, shortTime } from '../api/format'
import type { Booking, LocationDetails, ResourceType } from '../api/types'
import { ErrorBox, Spinner, errorText } from '../components/common'

export function AdminPage() {
  const [locations, setLocations] = useState<LocationDetails[] | null>(null)
  const [bookings, setBookings] = useState<Booking[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      const list = await api.locations()
      setLocations(await Promise.all(list.map(l => api.location(l.id))))
      setBookings(await api.allBookings())
    } catch (e) { setError(errorText(e)) }
  }, [])
  useEffect(() => { load() }, [load])

  const run = async (fn: () => Promise<unknown>) => {
    setError(null)
    try { await fn(); await load() } catch (e) { setError(errorText(e)) }
  }

  return (
    <>
      <h1>Адміністрування</h1>
      <ErrorBox error={error} />
      <NewLocationForm onCreate={data => run(() => api.createLocation(data))} />

      {!locations ? <Spinner /> : locations.map(l => (
        <div key={l.id} className="card admin-loc">
          <div className="row-between">
            <div>
              <h2>{l.name}</h2>
              <p className="muted">{l.address} · {shortTime(l.openFrom)}–{shortTime(l.openTo)} · {l.timeZoneId}</p>
            </div>
            <button className="btn btn-danger btn-sm"
              onClick={() => confirm(`Видалити «${l.name}» разом з ресурсами?`) && run(() => api.deleteLocation(l.id))}>
              Видалити
            </button>
          </div>
          <table className="table">
            <thead><tr><th>Ресурс</th><th>Тип</th><th>Місткість</th><th /></tr></thead>
            <tbody>
              {l.resources.map(r => (
                <tr key={r.id}>
                  <td>{r.name}{!r.isActive && <span className="muted"> (неактивний)</span>}</td>
                  <td>{resourceTypeLabel[r.type]}</td>
                  <td>{r.capacity}</td>
                  <td className="right">
                    <button className="btn btn-ghost btn-sm"
                      onClick={() => confirm(`Видалити «${r.name}»?`) && run(() => api.deleteResource(r.id))}>✕</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <NewResourceForm onCreate={data => run(() => api.createResource(l.id, data))} />
        </div>
      ))}

      <h2>Останні бронювання</h2>
      {!bookings ? <Spinner /> : bookings.length === 0 ? <p className="muted">Поки немає.</p> : (
        <table className="table card">
          <thead><tr><th>Коли</th><th>Ресурс</th><th>Користувач</th><th>Статус</th></tr></thead>
          <tbody>
            {bookings.map(b => (
              <tr key={b.id}>
                <td>{formatRange(b.start, b.end)}</td>
                <td>{b.resourceName} <span className="muted">· {b.locationName}</span></td>
                <td>{b.userEmail}</td>
                <td>{b.status === 'Active' ? 'Активне' : 'Скасовано'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

function NewLocationForm({ onCreate }: { onCreate: (d: { name: string; address: string; timeZoneId: string; openFrom: string; openTo: string }) => Promise<void> }) {
  const [name, setName] = useState('')
  const [address, setAddress] = useState('')
  const [openFrom, setOpenFrom] = useState('09:00')
  const [openTo, setOpenTo] = useState('18:00')

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    await onCreate({ name, address, timeZoneId: 'Europe/Kyiv', openFrom: `${openFrom}:00`, openTo: `${openTo}:00` })
    setName(''); setAddress('')
  }

  return (
    <form className="card form-inline" onSubmit={submit}>
      <strong>Нова локація</strong>
      <input placeholder="Назва" required value={name} onChange={e => setName(e.target.value)} />
      <input placeholder="Адреса" value={address} onChange={e => setAddress(e.target.value)} />
      <label>з <input type="time" step={3600} value={openFrom} onChange={e => setOpenFrom(e.target.value)} /></label>
      <label>до <input type="time" step={3600} value={openTo} onChange={e => setOpenTo(e.target.value)} /></label>
      <button className="btn btn-primary">Додати</button>
    </form>
  )
}

function NewResourceForm({ onCreate }: { onCreate: (d: { name: string; type: ResourceType; capacity: number; description: string }) => Promise<void> }) {
  const [name, setName] = useState('')
  const [type, setType] = useState<ResourceType>('Desk')
  const [capacity, setCapacity] = useState(1)
  const [description, setDescription] = useState('')

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    await onCreate({ name, type, capacity, description })
    setName(''); setDescription('')
  }

  return (
    <form className="form-inline" onSubmit={submit}>
      <input placeholder="Новий ресурс" required value={name} onChange={e => setName(e.target.value)} />
      <select value={type} onChange={e => setType(e.target.value as ResourceType)}>
        <option value="Desk">Робоче місце</option>
        <option value="MeetingRoom">Переговорна</option>
      </select>
      <input type="number" min={1} max={100} value={capacity} onChange={e => setCapacity(Number(e.target.value))} style={{ width: 80 }} />
      <input placeholder="Опис" value={description} onChange={e => setDescription(e.target.value)} />
      <button className="btn btn-ghost">+ Додати</button>
    </form>
  )
}
