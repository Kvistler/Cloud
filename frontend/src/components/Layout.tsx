import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function Layout() {
  const { user, isAdmin, logout } = useAuth()
  const navigate = useNavigate()

  return (
    <>
      <header className="topbar">
        <div className="container topbar-inner">
          <Link to="/" className="brand">
            <img src="/favicon.svg" alt="" width={28} height={28} />
            SlotBook
          </Link>
          <nav className="nav">
            <NavLink to="/" end>Локації</NavLink>
            {user && <NavLink to="/my">Мої бронювання</NavLink>}
            {user && <NavLink to="/notifications">Сповіщення</NavLink>}
            {isAdmin && <NavLink to="/admin">Адміністрування</NavLink>}
          </nav>
          <div className="nav-user">
            {user ? (
              <>
                <span className="muted">{user.displayName}</span>
                <button className="btn btn-ghost" onClick={() => { logout(); navigate('/') }}>Вийти</button>
              </>
            ) : (
              <>
                <NavLink to="/login" className="btn btn-ghost">Вхід</NavLink>
                <Link to="/register" className="btn btn-primary">Реєстрація</Link>
              </>
            )}
          </div>
        </div>
      </header>
      <main className="container page">
        <Outlet />
      </main>
      <footer className="container footer muted">SlotBook · навчальний проєкт з хмарних обчислень</footer>
    </>
  )
}
