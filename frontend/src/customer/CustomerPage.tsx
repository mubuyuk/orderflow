import { useEffect, useState } from 'react'
import { api, errorMessage, type MenuCategory, type Order, type Restaurant } from '../api'
import { formatPrice, phoneLink } from '../format'
import { HalfMoon } from '../HalfMoon'
import { useSessionState } from '../useSessionState'
import { Cart } from './Cart'
import { Confirmation } from './Confirmation'
import { Menu } from './Menu'

/** Quantity by product id. Prices always come from the menu. */
export type CartQuantities = Record<number, number>

export const MAX_QUANTITY = 50

export function CustomerPage() {
  const [data, setData] = useState<{ restaurant: Restaurant; menu: MenuCategory[] }>()
  const [loadError, setLoadError] = useState('')
  const [quantities, setQuantities] = useSessionState<CartQuantities>('orderflow.cart', {})
  const [confirmedOrder, setConfirmedOrder] = useSessionState<Order | null>('orderflow.order', null)

  async function load() {
    try {
      const [restaurant, menu] = await Promise.all([api.getRestaurant(), api.getMenu()])
      document.title = `${restaurant.name} – beställ för avhämtning`
      setData({ restaurant, menu })
      setLoadError('')
    } catch (error) {
      setLoadError(errorMessage(error))
    }
  }

  useEffect(() => {
    void load()
  }, [])

  if (!data) {
    return (
      <main className="page-message">
        {loadError ? (
          <>
            <h1>Menyn kunde inte visas</h1>
            <p role="alert">{loadError}</p>
            <button className="button" onClick={load}>
              Försök igen
            </button>
          </>
        ) : (
          <p role="status">Hämtar menyn…</p>
        )}
      </main>
    )
  }

  const { restaurant, menu } = data

  // Products that have left the menu since the cart was saved are dropped here.
  const lines = menu
    .flatMap((category) => category.products)
    .filter((product) => quantities[product.id] > 0)
    .map((product) => ({ product, quantity: quantities[product.id] }))
  const count = lines.reduce((sum, line) => sum + line.quantity, 0)
  const total = lines.reduce((sum, line) => sum + line.quantity * line.product.price, 0)

  function setQuantity(productId: number, quantity: number) {
    setQuantities((current) => {
      const next = { ...current }
      if (quantity > 0) {
        next[productId] = Math.min(quantity, MAX_QUANTITY)
      } else {
        delete next[productId]
      }
      return next
    })
  }

  function handleConfirmed(order: Order) {
    setQuantities({})
    setConfirmedOrder(order)
    window.scrollTo(0, 0)
  }

  return (
    <>
      <header className="hero">
        <div className="hero-inner">
          <p className="hero-tagline">{restaurant.tagline}</p>
          <h1>{restaurant.name}</h1>
          <p className="hero-description">{restaurant.description}</p>
          <p className="hero-pickup">
            Klar för avhämtning om cirka {restaurant.pickupEstimateMinutes} minuter
          </p>
        </div>
        <HalfMoon />
      </header>

      {confirmedOrder ? (
        <Confirmation
          order={confirmedOrder}
          restaurant={restaurant}
          onNewOrder={() => setConfirmedOrder(null)}
        />
      ) : (
        <main className="shop">
          <div className="shop-menu">
            <Menu menu={menu} quantities={quantities} onSetQuantity={setQuantity} />
            {count > 0 && (
              <a className="cart-bar" href="#varukorg">
                <span>
                  Till varukorgen <span className="cart-bar-count">{count} st</span>
                </span>
                <strong>{formatPrice(total)}</strong>
              </a>
            )}
          </div>
          <Cart
            lines={lines}
            total={total}
            onSetQuantity={setQuantity}
            onConfirmed={handleConfirmed}
            onMenuChanged={load}
          />
        </main>
      )}

      <footer className="footer">
        <div className="footer-inner">
          <section>
            <h2>Hitta hit</h2>
            <address>
              {restaurant.address}
              <br />
              {restaurant.postalCode} {restaurant.city}
              <br />
              <a href={phoneLink(restaurant.phoneNumber)}>{restaurant.phoneNumber}</a>
            </address>
          </section>
          <section>
            <h2>Öppettider</h2>
            <dl>
              {restaurant.openingHours.map(({ days, hours }) => (
                <div key={days}>
                  <dt>{days}</dt>
                  <dd>{hours}</dd>
                </div>
              ))}
            </dl>
          </section>
          <section>
            <h2>Allergier</h2>
            <p>{restaurant.allergyInfo}</p>
          </section>
        </div>
      </footer>
    </>
  )
}
