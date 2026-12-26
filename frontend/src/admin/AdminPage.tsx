import { useEffect, useState } from 'react'
import { api, ApiError, errorMessage } from '../api'
import { LoginForm } from './LoginForm'
import { OrderBoard } from './OrderBoard'

export function AdminPage() {
  // undefined = not checked yet, null = logged out
  const [username, setUsername] = useState<string | null>()
  const [error, setError] = useState('')

  async function checkLogin() {
    try {
      setUsername((await api.getStaff()).username)
      setError('')
    } catch (caught) {
      if (caught instanceof ApiError && caught.status === 401) {
        setUsername(null)
      } else {
        setError(errorMessage(caught))
      }
    }
  }

  useEffect(() => {
    document.title = 'Beställningar – personal'
    void checkLogin()
  }, [])

  if (error) {
    return (
      <main className="page-message">
        <p role="alert">{error}</p>
        <button className="button" onClick={checkLogin}>
          Försök igen
        </button>
      </main>
    )
  }

  if (username === undefined) {
    return (
      <main className="page-message">
        <p role="status">Laddar…</p>
      </main>
    )
  }

  return username === null ? (
    <LoginForm onLoggedIn={checkLogin} />
  ) : (
    <OrderBoard username={username} onLoggedOut={() => setUsername(null)} />
  )
}
