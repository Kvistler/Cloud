import http from 'k6/http'
import { check, sleep } from 'k6'

const BASE = __ENV.BASE_URL || 'http://localhost:8080'
const USERS = 20

export const options = {
  scenarios: {
    users: {
      executor: 'ramping-vus',
      stages: [
        { duration: '30s', target: 50 },
        { duration: '60s', target: 50 },
        { duration: '10s', target: 0 },
      ],
    },
  },
  summaryTrendStats: ['avg', 'med', 'p(90)', 'p(95)', 'max'],
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{name:locations}': ['p(95)<2000'],
    'http_req_duration{name:availability}': ['p(95)<2000'],
    'http_req_duration{name:create booking}': ['p(95)<2000'],
    'http_req_duration{name:cancel booking}': ['p(95)<2000'],
    'http_req_duration{name:my bookings}': ['p(95)<2000'],
  },
}

const json = { headers: { 'Content-Type': 'application/json' } }
const auth = token => ({ headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` } })

export function setup() {
  const tokens = []
  const stamp = Date.now()
  for (let i = 0; i < USERS; i++) {
    const res = http.post(`${BASE}/api/auth/register`, JSON.stringify({
      email: `load${stamp}-${i}@test.ua`, password: 'password1', displayName: `Load ${i}`,
    }), json)
    tokens.push(res.json('accessToken'))
  }
  const resources = []
  for (const loc of http.get(`${BASE}/api/locations`).json()) {
    for (const r of http.get(`${BASE}/api/locations/${loc.id}`).json('resources')) resources.push(r.id)
  }
  return { tokens, resources }
}

function day(offset) {
  const d = new Date(Date.now() + offset * 86400000)
  return d.toISOString().slice(0, 10)
}

export default function (data) {
  const token = data.tokens[__VU % data.tokens.length]
  const resource = data.resources[Math.floor(Math.random() * data.resources.length)]

  const list = http.get(`${BASE}/api/locations`, { tags: { name: 'locations' } })
  check(list, { 'locations 200': r => r.status === 200 })

  const avail = http.get(`${BASE}/api/resources/${resource}/availability?date=${day(1 + Math.floor(Math.random() * 13))}`,
    { tags: { name: 'availability' } })
  check(avail, { 'availability 200': r => r.status === 200 })

  if (Math.random() < 0.3 && avail.status === 200) {
    const free = avail.json('slots').filter(s => s.isFree && !s.isPast)
    if (free.length > 0) {
      const slot = free[Math.floor(Math.random() * free.length)]
      const created = http.post(`${BASE}/api/bookings`,
        JSON.stringify({ resourceId: resource, start: slot.start, end: slot.end }),
        Object.assign(auth(token), { tags: { name: 'create booking' } }))
      check(created, { 'booking 201/409': r => r.status === 201 || r.status === 409 })
      if (created.status === 201) {
        const cancel = http.post(`${BASE}/api/bookings/${created.json('id')}/cancel`, null,
          Object.assign(auth(token), { tags: { name: 'cancel booking' } }))
        check(cancel, { 'cancel 204': r => r.status === 204 })
      }
    }
  }

  http.get(`${BASE}/api/bookings/my`, Object.assign(auth(token), { tags: { name: 'my bookings' } }))
  sleep(0.5)
}
