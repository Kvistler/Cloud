import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ErrorBox, errorText } from '../components/common'

function useAfterAuth() {
  const navigate = useNavigate()
  const from = (useLocation().state as { from?: string } | null)?.from ?? '/'
  return () => navigate(from, { replace: true })
}

export function LoginPage() {
  const { login } = useAuth()
  const done = useAfterAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true); setError(null)
    try { await login(email, password); done() } catch (err) { setError(errorText(err)) } finally { setBusy(false) }
  }

  return (
    <div className="auth-card card">
      <h1>Вхід</h1>
      <form onSubmit={submit} className="form">
        <label>Email<input type="email" required value={email} onChange={e => setEmail(e.target.value)} autoComplete="email" /></label>
        <label>Пароль<input type="password" required value={password} onChange={e => setPassword(e.target.value)} autoComplete="current-password" /></label>
        <ErrorBox error={error} />
        <button className="btn btn-primary" disabled={busy}>{busy ? 'Входимо…' : 'Увійти'}</button>
      </form>
      <p className="muted">Немає акаунта? <Link to="/register">Зареєструватися</Link></p>
    </div>
  )
}

export function RegisterPage() {
  const { register } = useAuth()
  const done = useAfterAuth()
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true); setError(null)
    try { await register(email, password, name); done() } catch (err) { setError(errorText(err)) } finally { setBusy(false) }
  }

  return (
    <div className="auth-card card">
      <h1>Реєстрація</h1>
      <form onSubmit={submit} className="form">
        <label>Ім'я<input required value={name} onChange={e => setName(e.target.value)} autoComplete="name" /></label>
        <label>Email<input type="email" required value={email} onChange={e => setEmail(e.target.value)} autoComplete="email" /></label>
        <label>Пароль <span className="muted">(мінімум 8 символів, з цифрою)</span>
          <input type="password" required minLength={8} value={password} onChange={e => setPassword(e.target.value)} autoComplete="new-password" />
        </label>
        <ErrorBox error={error} />
        <button className="btn btn-primary" disabled={busy}>{busy ? 'Створюємо…' : 'Створити акаунт'}</button>
      </form>
      <p className="muted">Вже є акаунт? <Link to="/login">Увійти</Link></p>
    </div>
  )
}
