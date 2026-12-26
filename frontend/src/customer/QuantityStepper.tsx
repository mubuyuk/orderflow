import { MAX_QUANTITY } from './CustomerPage'

interface Props {
  name: string
  quantity: number
  onChange: (quantity: number) => void
}

export function QuantityStepper({ name, quantity, onChange }: Props) {
  return (
    <div className="stepper" role="group" aria-label={`Antal ${name}`}>
      <button type="button" aria-label={`Minska ${name}`} onClick={() => onChange(quantity - 1)}>
        −
      </button>
      <output>{quantity}</output>
      <button
        type="button"
        aria-label={`Öka ${name}`}
        disabled={quantity >= MAX_QUANTITY}
        onClick={() => onChange(quantity + 1)}
      >
        +
      </button>
    </div>
  )
}
