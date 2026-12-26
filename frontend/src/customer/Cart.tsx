import { useState, type FormEvent } from 'react'
import { api, ApiError, errorMessage, type Order, type Product } from '../api'
import { formatPrice } from '../format'
import { QuantityStepper } from './QuantityStepper'

interface Props {
  lines: { product: Product; quantity: number }[]
  total: number
  onSetQuantity: (productId: number, quantity: number) => void
  onConfirmed: (order: Order) => void
  onMenuChanged: () => void
}

export function Cart({ lines, total, onSetQuantity, onConfirmed, onMenuChanged }: Props) {
  const [customerName, setCustomerName] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [isSending, setIsSending] = useState(false)
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setIsSending(true)
    setError('')
    setFieldErrors({})
    try {
      const order = await api.createOrder({
        customerName,
        phoneNumber,
        items: lines.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
      })
      onConfirmed(order)
    } catch (caught) {
      setError(errorMessage(caught))
      if (caught instanceof ApiError) {
        setFieldErrors(caught.fieldErrors)
        if (caught.fieldErrors.items) onMenuChanged()
      }
      setIsSending(false)
    }
  }

  const nameError = fieldErrors.customerName?.[0]
  const phoneError = fieldErrors.phoneNumber?.[0]

  return (
    <aside id="varukorg" className="cart" aria-labelledby="cart-heading">
      <h2 id="cart-heading">Varukorg</h2>

      {lines.length === 0 ? (
        <p className="cart-empty">Varukorgen är tom. Lägg till något från menyn.</p>
      ) : (
        <>
          <ul className="cart-lines">
            {lines.map(({ product, quantity }) => (
              <li key={product.id}>
                <span className="cart-line-name">{product.name}</span>
                <span className="cart-line-total">{formatPrice(product.price * quantity)}</span>
                <QuantityStepper
                  name={product.name}
                  quantity={quantity}
                  onChange={(next) => onSetQuantity(product.id, next)}
                />
                <button
                  type="button"
                  className="button-link"
                  aria-label={`Ta bort ${product.name}`}
                  onClick={() => onSetQuantity(product.id, 0)}
                >
                  Ta bort
                </button>
              </li>
            ))}
          </ul>

          <p className="cart-total">
            <span>Totalt</span>
            <strong>{formatPrice(total)}</strong>
          </p>

          <form onSubmit={handleSubmit}>
            <label htmlFor="customer-name">Namn</label>
            <input
              id="customer-name"
              autoComplete="name"
              required
              maxLength={100}
              value={customerName}
              onChange={(event) => setCustomerName(event.target.value)}
              aria-invalid={!!nameError}
              aria-describedby={nameError ? 'customer-name-error' : undefined}
            />
            {nameError && (
              <p id="customer-name-error" className="field-error">
                {nameError}
              </p>
            )}

            <label htmlFor="phone-number">Telefonnummer</label>
            <input
              id="phone-number"
              type="tel"
              autoComplete="tel"
              required
              maxLength={20}
              value={phoneNumber}
              onChange={(event) => setPhoneNumber(event.target.value)}
              aria-invalid={!!phoneError}
              aria-describedby={phoneError ? 'phone-number-error' : undefined}
            />
            {phoneError && (
              <p id="phone-number-error" className="field-error">
                {phoneError}
              </p>
            )}

            {error && (
              <p className="form-error" role="alert">
                {error} {fieldErrors.items?.[0]}
              </p>
            )}

            <button className="button button-primary" disabled={isSending}>
              {isSending ? 'Skickar…' : 'Skicka beställning'}
            </button>
            <p className="form-note">Du betalar när du hämtar maten.</p>
          </form>
        </>
      )}
    </aside>
  )
}
