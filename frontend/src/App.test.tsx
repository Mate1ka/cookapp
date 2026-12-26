import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import catalog from '../public/demo/recipes.json'
import App from './App'
import { ErrorBoundary } from './ui/ErrorBoundary'

const fetchCatalog = vi.fn()

beforeEach(() => {
  window.history.replaceState(null, '', '/')
  vi.stubGlobal('scrollTo', vi.fn())
  vi.stubGlobal(
    'fetch',
    fetchCatalog.mockImplementation(async () => Response.json(catalog)),
  )
})

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  fetchCatalog.mockReset()
})

test('загружает каталог и показывает сумму всей покупки с источником и периодом', async () => {
  render(<App />)
  expect(screen.getByRole('status').textContent).toContain('Загружаем')
  await screen.findByRole('heading', { name: 'Что приготовить?' })
  expect(screen.getByText('Казань · Росстат · октябрь 2026 · Пример цен')).toBeDefined()
  expect(
    screen.getByRole('link', { name: /Тыквенный крем-суп.*≈ 140 ₽ за всю покупку/ }),
  ).toBeDefined()
})

test('проверяет бюджет, сохраняет фильтры при возврате из карточки и сбрасывает их', async () => {
  render(<App />)
  const budget = await screen.findByRole('textbox', { name: 'Бюджет на покупку' })
  const submit = screen.getByRole('button', { name: 'Найти' })
  fireEvent.change(budget, { target: { value: '-1' } })
  fireEvent.click(submit)
  expect((await screen.findByRole('alert')).textContent).toContain('от 0 ₽')
  expect(budget.getAttribute('aria-invalid')).toBe('true')

  fireEvent.change(budget, { target: { value: '0' } })
  fireEvent.click(submit)
  await screen.findByText('Ничего не нашлось')
  fireEvent.change(screen.getByRole('searchbox'), { target: { value: 'тыква' } })
  fireEvent.change(budget, { target: { value: '140,00' } })
  fireEvent.click(submit)
  fireEvent.click(await screen.findByRole('link', { name: /Тыквенный крем-суп/ }))
  await screen.findByRole('heading', { name: 'Ингредиенты' })
  fireEvent.click(screen.getByRole('link', { name: 'В каталог' }))
  await screen.findByDisplayValue('тыква')
  expect(screen.getAllByRole('listitem')).toHaveLength(1)
  fireEvent.click(screen.getByRole('button', { name: 'Сбросить' }))
  await screen.findByText('Греческий салат')
  expect(fetchCatalog).toHaveBeenCalledTimes(1)
})

test('сохраняет навигацию на 404 и выделяет текущий раздел', async () => {
  window.history.replaceState(null, '', '/missing')
  render(<App />)
  expect(screen.getByRole('heading').textContent).toContain('404')
  const favorites = screen.getByRole('link', { name: 'Избранное' })
  fireEvent.click(favorites)
  await screen.findByRole('heading', { name: 'Избранное' })
  expect(favorites.getAttribute('aria-current')).toBe('page')
  fireEvent.click(screen.getByRole('link', { name: 'В каталог' }))
  await screen.findByRole('search')
})

test('после ошибки загрузки позволяет повторить запрос', async () => {
  fetchCatalog.mockResolvedValueOnce(new Response(null, { status: 503 }))
  render(<App />)
  expect((await screen.findByRole('alert')).textContent).toContain('Не удалось загрузить')
  fireEvent.click(screen.getByRole('button', { name: 'Повторить' }))
  await screen.findByRole('search')
  expect(fetchCatalog).toHaveBeenCalledTimes(2)
})

test('перехватывает ошибку отрисовки и повторно открывает страницу', () => {
  vi.spyOn(console, 'error').mockImplementation(() => {})
  let broken = true
  function Page() {
    if (broken) throw new Error('test')
    return <p>Готово</p>
  }
  render(
    <ErrorBoundary>
      <Page />
    </ErrorBoundary>,
  )
  expect(screen.getByRole('alert').textContent).toContain('Не удалось показать')
  broken = false
  fireEvent.click(screen.getByRole('button', { name: 'Повторить' }))
  expect(screen.getByText('Готово')).toBeDefined()
})
