import type { Order, Restaurant } from '../api'
import { formatPrice, formatTime } from '../format'

interface Props {
  order: Order
  restaurant: Restaurant
  onNewOrder: () => void
}

export function Confirmation({ order, restaurant, onNewOrder }: Props) {
  return (
    <main className="confirmation">
      <div className="receipt">
        <h2>Tack {order.customerName}, vi har tagit emot din beställning!</h2>
        <p className="receipt-number">
          <span>Ordernummer</span>
          <strong>{order.orderNumber}</strong>
        </p>
        <p>
          Beställd {formatTime(order.createdAt)}. Maten är klar om cirka{' '}
          {restaurant.pickupEstimateMinutes} minuter. Säg ditt ordernummer när du hämtar på{' '}
          {restaurant.address}, {restaurant.city}.
        </p>
        <ul className="order-lines">
          {order.items.map((item) => (
            <li key={item.productName}>
              <span>
                {item.quantity} × {item.productName}
              </span>
              <span>{formatPrice(item.lineTotal)}</span>
            </li>
          ))}
        </ul>
        <p className="cart-total">
          <span>Att betala vid avhämtning</span>
          <strong>{formatPrice(order.totalAmount)}</strong>
        </p>
        <button className="button" onClick={onNewOrder}>
          Gör en ny beställning
        </button>
      </div>
    </main>
  )
}
