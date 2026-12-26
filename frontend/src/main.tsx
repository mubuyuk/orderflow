import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource-variable/bricolage-grotesque'
import './index.css'
import { AdminPage } from './admin/AdminPage'
import { CustomerPage } from './customer/CustomerPage'

// Two pages do not justify a router dependency.
const isAdmin = /^\/admin\/?$/.test(window.location.pathname)

createRoot(document.getElementById('root')!).render(
  <StrictMode>{isAdmin ? <AdminPage /> : <CustomerPage />}</StrictMode>,
)
