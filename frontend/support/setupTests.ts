import '@testing-library/jest-dom'
import { afterEach } from 'vitest'
import { cleanup } from '@testing-library/react'

// Garante que o DOM é limpo após cada teste, evitando vazamentos de estado
afterEach(() => {
  cleanup()
})
