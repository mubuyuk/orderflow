export interface Restaurant {
  name: string
  tagline: string
  description: string
  address: string
  postalCode: string
  city: string
  phoneNumber: string
  pickupEstimateMinutes: number
  allergyInfo: string
  openingHours: { days: string; hours: string }[]
}

export interface Product {
  id: number
  name: string
  description: string | null
  price: number
}

export interface MenuCategory {
  id: number
  slug: string
  name: string
  description: string | null
  products: Product[]
}

export type OrderStatus = 'Received' | 'Ready'

export interface Order {
  orderNumber: number
  customerName: string
  phoneNumber: string
  status: OrderStatus
  totalAmount: number
  createdAt: string
  readyAt: string | null
  items: { productName: string; unitPrice: number; quantity: number; lineTotal: number }[]
}

export interface NewOrder {
  customerName: string
  phoneNumber: string
  items: { productId: number; quantity: number }[]
}

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

const statusMessages: Record<number, string> = {
  429: 'För många försök. Vänta en minut och försök igen.',
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, init)
  } catch {
    throw new ApiError(0, 'Ingen kontakt med servern. Kontrollera din anslutning och försök igen.')
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    const message =
      statusMessages[response.status] ??
      (response.status < 500 ? problem?.title : null) ??
      'Något gick fel hos oss. Försök igen om en stund.'
    throw new ApiError(response.status, message, problem?.errors)
  }

  return response.status === 204 ? (undefined as T) : response.json()
}

function postJson<T>(path: string, body: unknown, headers: Record<string, string> = {}) {
  return request<T>(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...headers },
    body: JSON.stringify(body),
  })
}

// Tokens are bound to the logged in user, so a fresh one is fetched for every staff action.
async function postWithCsrf<T>(path: string, body: unknown = {}) {
  const { token } = await request<{ token: string }>('/api/auth/csrf-token')
  return postJson<T>(path, body, { 'X-CSRF-TOKEN': token })
}

export const api = {
  getRestaurant: () => request<Restaurant>('/api/restaurant'),
  getMenu: () => request<MenuCategory[]>('/api/menu'),
  createOrder: (order: NewOrder) => postJson<Order>('/api/orders', order),

  getStaff: () => request<{ username: string }>('/api/auth/me'),
  login: (username: string, password: string) =>
    postWithCsrf<void>('/api/auth/login', { username, password }),
  logout: () => postWithCsrf<void>('/api/auth/logout'),
  getOrders: (status: OrderStatus) => request<Order[]>(`/api/admin/orders?status=${status}`),
  markReady: (orderNumber: number) =>
    postWithCsrf<Order>(`/api/admin/orders/${orderNumber}/ready`),
}

export function errorMessage(error: unknown) {
  return error instanceof ApiError ? error.message : 'Något gick fel. Försök igen.'
}
