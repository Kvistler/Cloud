import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { RequireAuth } from './components/common'
import { Layout } from './components/Layout'
import { AdminPage } from './pages/AdminPage'
import { LoginPage, RegisterPage } from './pages/AuthPages'
import { LocationPage, LocationsPage } from './pages/LocationsPage'
import { MyBookingsPage } from './pages/MyBookingsPage'
import { NotificationsPage } from './pages/NotificationsPage'
import { ResourcePage } from './pages/ResourcePage'

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route index element={<LocationsPage />} />
            <Route path="locations/:id" element={<LocationPage />} />
            <Route path="resources/:id" element={<ResourcePage />} />
            <Route path="login" element={<LoginPage />} />
            <Route path="register" element={<RegisterPage />} />
            <Route path="my" element={<RequireAuth><MyBookingsPage /></RequireAuth>} />
            <Route path="notifications" element={<RequireAuth><NotificationsPage /></RequireAuth>} />
            <Route path="admin" element={<RequireAuth admin><AdminPage /></RequireAuth>} />
            <Route path="*" element={<p>Сторінку не знайдено.</p>} />
          </Route>
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
