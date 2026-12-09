import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// У dev-режимі запити /api проксуються на локальний бекенд,
// у хмарі CloudFront так само маршрутизує /api/* на Elastic Beanstalk.
// Тому фронтенд завжди звертається до відносного шляху /api і не потребує CORS.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: process.env.VITE_API_PROXY ?? 'http://localhost:5000', changeOrigin: true },
    },
  },
})
