import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./support/setupTests.ts'],
    coverage: {
      provider: 'v8',
      reporter: ['text', 'html'],
      include: ['../app/web/src/**/*.{ts,tsx}'],
      exclude: ['**/*.test.*', '**/node_modules/**'],
    },
    include: ['unit/**/*.test.{ts,tsx}'],
  },
  resolve: {
    alias: {
      // Adjust this if the app uses path aliases
      '@': '../app/web/src',
    },
  },
})
