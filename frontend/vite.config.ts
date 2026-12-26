import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // The browser only talks to Vite, so cookies are same-origin and no CORS setup is needed.
    proxy: { '/api': 'http://localhost:5080' },
  },
})
