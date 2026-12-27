import { expect, test } from '@playwright/test'

test('поиск по бюджету и возврат в каталог после перезагрузки рецепта', async ({ page }) => {
  await page.goto('/')
  const budget = page.getByRole('textbox', { name: 'Бюджет на покупку' })
  await budget.fill('140')
  await page.getByRole('button', { name: 'Найти' }).click()
  await expect(page.getByRole('listitem')).toHaveCount(1)
  await page.getByRole('link', { name: /Тыквенный крем-суп/ }).click()

  await expect(page.getByRole('heading', { level: 1, name: 'Тыквенный крем-суп' })).toBeVisible()
  await page.reload()
  await expect(page.getByRole('article')).toContainText('≈ 140 ₽ за всю покупку')
  await page.getByRole('link', { name: 'В каталог' }).click()
  await expect(budget).toHaveValue('140')
  await expect(page.getByRole('listitem')).toHaveCount(1)
})
