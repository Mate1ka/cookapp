import { zodResolver } from '@hookform/resolvers/zod'
import { Carrot, Search, Wallet } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { ru } from '../ru'

const schema = z.object({
  query: z.string().trim(),
  budget: z
    .string()
    .trim()
    .transform(value => value.replace(',', '.'))
    .refine(
      value => !value || (/^\d+(\.\d+)?$/.test(value) && Number.isFinite(Number(value))),
      ru.search.invalidBudget,
    ),
})

export type SearchValues = z.infer<typeof schema>

type CatalogSearchProps = {
  values: SearchValues
  onSearch: (values: SearchValues) => void
}

export function CatalogSearch({ values, onSearch }: CatalogSearchProps) {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<SearchValues>({
    resolver: zodResolver(schema),
    values,
  })

  return (
    <section className="hero">
      <div className="container">
        <h1>{ru.search.title}</h1>
        <form className="catalog-search" role="search" noValidate onSubmit={handleSubmit(onSearch)}>
          <label>
            {ru.search.query}
            <span className="field">
              <Carrot />
              <input type="search" placeholder={ru.search.example} {...register('query')} />
            </span>
          </label>
          <label>
            {ru.search.budget}
            <span className="field">
              <Wallet />
              <input
                inputMode="decimal"
                placeholder={ru.search.unlimited}
                aria-invalid={!!errors.budget}
                aria-describedby={errors.budget ? 'budget-error' : undefined}
                {...register('budget')}
              />
              <span aria-hidden="true">₽</span>
            </span>
          </label>
          <button type="submit" className="button">
            <Search />
            {ru.search.submit}
          </button>
          {errors.budget && (
            <p id="budget-error" role="alert">
              {errors.budget.message}
            </p>
          )}
        </form>
      </div>
    </section>
  )
}
