import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export const Spinner = () => <div className="spinner" aria-label="Завантаження" />

export const ErrorBox = ({ error }: { error: string | null }) =>
  error ? <div className="alert alert-error">{error}</div> : null

export function RequireAuth({ children, admin = false }: { children: ReactNode; admin?: boolean }) {
  const { user, loading, isAdmin } = useAuth()
  const location = useLocation()
  if (loading) return <Spinner />
  if (!user) return <Navigate to="/login" state={{ from: location.pathname }} replace />
  if (admin && !isAdmin) return <Navigate to="/" replace />
  return <>{children}</>
}

export const errorText = (e: unknown) => (e instanceof Error ? e.message : 'Невідома помилка')
