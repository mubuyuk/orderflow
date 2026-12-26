import { useState, type FormEvent } from 'react'
import { api, errorMessage } from '../api'

export function LoginForm({ onLoggedIn }: { onLoggedIn: () => Promise<void> }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [isSending, setIsSending] = useState(false)
  const [error, setError] = useState('')

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setIsSending(true)
    setError('')
    try {
      await api.login(username, password)
      await onLoggedIn()
    } catch (caught) {
      setError(errorMessage(caught))
      setPassword('')
      setIsSending(false)
    }
  }

  return (
    <main className="login">
      <form className="login-card" onSubmit={handleSubmit}>
        <h1>Personalinloggning</h1>
        <label htmlFor="username">Användarnamn</label>
        <input
          id="username"
          autoComplete="username"
          autoCapitalize="none"
          required
          value={username}
          onChange={(event) => setUsername(event.target.value)}
        />
        <label htmlFor="password">Lösenord</label>
        <input
          id="password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
        />
        {error && (
          <p className="form-error" role="alert">
            {error}
          </p>
        )}
        <button className="button button-primary" disabled={isSending}>
          {isSending ? 'Loggar in…' : 'Logga in'}
        </button>
      </form>
    </main>
  )
}
