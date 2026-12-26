import type { MenuCategory } from '../api'
import { formatPrice } from '../format'
import type { CartQuantities } from './CustomerPage'
import { QuantityStepper } from './QuantityStepper'

interface Props {
  menu: MenuCategory[]
  quantities: CartQuantities
  onSetQuantity: (productId: number, quantity: number) => void
}

export function Menu({ menu, quantities, onSetQuantity }: Props) {
  return (
    <>
      <nav className="category-nav" aria-label="Menykategorier">
        {menu.map((category) => (
          <a key={category.id} href={`#${category.slug}`}>
            {category.name}
          </a>
        ))}
      </nav>

      {menu.map((category) => (
        <section key={category.id} id={category.slug} className="category">
          <h2>{category.name}</h2>
          {category.description && <p className="category-description">{category.description}</p>}
          <ul>
            {category.products.map((product) => {
              const quantity = quantities[product.id] ?? 0
              return (
                <li key={product.id} className="product">
                  <div className="product-text">
                    <h3>{product.name}</h3>
                    {product.description && <p>{product.description}</p>}
                  </div>
                  <p className="product-price">{formatPrice(product.price)}</p>
                  <div className="product-action">
                    {quantity > 0 ? (
                      <QuantityStepper
                        name={product.name}
                        quantity={quantity}
                        onChange={(next) => onSetQuantity(product.id, next)}
                      />
                    ) : (
                      <button
                        className="button button-add"
                        aria-label={`Lägg till ${product.name}`}
                        onClick={() => onSetQuantity(product.id, 1)}
                      >
                        Lägg till
                      </button>
                    )}
                  </div>
                </li>
              )
            })}
          </ul>
        </section>
      ))}
    </>
  )
}
