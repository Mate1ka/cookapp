import { z } from 'zod'

const catalogSchema = z.object({
  city: z.string().min(1),
  source: z.string().min(1),
  period: z.string().min(1),
  recipes: z.array(
    z.object({
      id: z.string().regex(/^[a-z0-9-]+$/),
      name: z.string().min(1),
      minutes: z.int().positive(),
      servings: z.int().positive(),
      purchaseCost: z.number().nonnegative(),
      ingredients: z.array(z.string()),
      directions: z.string(),
    }),
  ),
})

export type Catalog = z.infer<typeof catalogSchema>
export type Recipe = Catalog['recipes'][number]

export async function loadDemoCatalog({ signal }: { signal: AbortSignal }): Promise<Catalog> {
  const response = await fetch('/demo/recipes.json', { signal })
  if (!response.ok) throw new Error(`HTTP ${response.status}`)

  return catalogSchema.parse(await response.json())
}
