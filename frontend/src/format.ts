export function formatPrice(amount: number) {
  return new Intl.NumberFormat('sv-SE', {
    style: 'currency',
    currency: 'SEK',
    minimumFractionDigits: Number.isInteger(amount) ? 0 : 2,
  }).format(amount)
}

const timeFormat = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  hour: '2-digit',
  minute: '2-digit',
})

const dateFormat = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  day: 'numeric',
  month: 'short',
})

/** Shows only the time for today's orders and adds the date for older ones. */
export function formatTime(iso: string) {
  const date = new Date(iso)
  const day = dateFormat.format(date)
  const time = timeFormat.format(date)
  return day === dateFormat.format(new Date()) ? time : `${day} ${time}`
}

export function phoneLink(phoneNumber: string) {
  return `tel:${phoneNumber.replace(/[^+\d]/g, '')}`
}
