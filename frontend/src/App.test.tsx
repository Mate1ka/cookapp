import { render, screen, within } from '@testing-library/react'
import { expect, test } from 'vitest'
import App from './App'

test('показывает название приложения в основном заголовке', () => {
  render(<App />)

  const main = screen.getByRole('main')
  const heading = within(main).getByRole('heading', { level: 1 })
  expect(heading.textContent).toBe('Общая база рецептов')
})
