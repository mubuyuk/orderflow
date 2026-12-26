import { useCallback, useEffect, useState } from 'react'
import { api, ApiError, errorMessage, type Order, type OrderStatus } from '../api'
import { formatPrice, formatTime, phoneLink } from '../format'

const POLL_INTERVAL_MS = 10_000

interface Props {
  username: string
  onLoggedOut: () => void
}

export function OrderBoard({ username, onLoggedOut }: Props) {
  const [tab, setTab] = useState<OrderStatus>('Received')
  const [orders, setOrders] = useState<Record<OrderStatus, Order[]>>()
  const [savingOrder, setSavingOrder] = useState<number>()
  const [error, setError] = useState('')

  const handleError = useCallback(
    (caught: unknown) => {
      if (caught instanceof ApiError && caught.status === 401) {
        onLoggedOut()
      } else {
        setError(errorMessage(caught))
      }
    },
    [onLoggedOut],
  )

  const refresh = useCallback(async () => {
    try {
      const [received, ready] = await Promise.all([
        api.getOrders('Received'),
        api.getOrders('Ready'),
      ])
      setOrders({ Received: received, Ready: ready })
      setError('')
    } catch (caught) {
      handleError(caught)
    }
  }, [handleError])

  useEffect(() => {
    void refresh()
    const timer = setInterval(refresh, POLL_INTERVAL_MS)
    return () => clearInterval(timer)
  }, [refresh])

  async function handleReady(orderNumber: number) {
    setSavingOrder(orderNumber)
    try {
      await api.markReady(orderNumber)
      await refresh()
    } catch (caught) {
      handleError(caught)
    } finally {
      setSavingOrder(undefined)
    }
  }

  async function handleLogout() {
    try {
      await api.logout()
      onLoggedOut()
    } catch (caught) {
      handleError(caught)
    }
  }

  const visible = orders?.[tab]

  return (
    <>
      <header className="admin-header">
        <h1>Beställningar</h1>
        <p>
          <span>{username}</span>
          <button className="button button-on-dark" onClick={handleLogout}>
            Logga ut
          </button>
        </p>
      </header>

      <main className="admin">
        <div className="admin-tabs" role="group" aria-label="Visa beställningar">
          <button aria-pressed={tab === 'Received'} onClick={() => setTab('Received')}>
            Inkommande {orders && `(${orders.Received.length})`}
          </button>
          <button aria-pressed={tab === 'Ready'} onClick={() => setTab('Ready')}>
            Färdiga
          </button>
        </div>

        {error && (
          <p className="form-error" role="alert">
            {error}
          </p>
        )}
        {!visible && !error && <p role="status">Hämtar beställningar…</p>}
        {visible?.length === 0 && (
          <p className="admin-empty">
            {tab === 'Received'
              ? 'Inga inkommande beställningar just nu. Listan uppdateras automatiskt.'
              : 'Inga färdiga beställningar än.'}
          </p>
        )}

        <ul className="tickets">
          {visible?.map((order) => (
            <li key={order.orderNumber} className={`ticket ticket-${tab.toLowerCase()}`}>
              <div className="ticket-head">
                <h2>{order.orderNumber}</h2>
                <p>
                  Beställd <time dateTime={order.createdAt}>{formatTime(order.createdAt)}</time>
                  {order.readyAt && (
                    <>
                      <br />
                      Klar <time dateTime={order.readyAt}>{formatTime(order.readyAt)}</time>
                    </>
                  )}
                </p>
              </div>
              <ul className="order-lines">
                {order.items.map((item) => (
                  <li key={item.productName}>
                    <span>
                      <strong>{item.quantity} ×</strong> {item.productName}
                    </span>
                    <span>{formatPrice(item.lineTotal)}</span>
                  </li>
                ))}
              </ul>
              <p className="cart-total">
                <span>Totalt</span>
                <strong>{formatPrice(order.totalAmount)}</strong>
              </p>
              <p className="ticket-customer">
                {order.customerName}
                <a href={phoneLink(order.phoneNumber)}>{order.phoneNumber}</a>
              </p>
              {tab === 'Received' && (
                <button
                  className="button button-primary"
                  aria-label={`Markera order ${order.orderNumber} som klar`}
                  disabled={savingOrder !== undefined}
                  onClick={() => handleReady(order.orderNumber)}
                >
                  {savingOrder === order.orderNumber ? 'Sparar…' : 'Markera som klar'}
                </button>
              )}
            </li>
          ))}
        </ul>
      </main>
    </>
  )
}
