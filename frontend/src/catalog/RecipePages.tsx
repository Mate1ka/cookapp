import { useQuery } from '@tanstack/react-query'
import {
  ArrowDownUp,
  ArrowLeft,
  ArrowRight,
  ChevronDown,
  Clock3,
  MapPin,
  ShoppingBasket,
  UsersRound,
  X,
} from 'lucide-react'
import { Link, useLocation, useParams, useSearchParams } from 'react-router'
import { ru } from '../ru'
import { ErrorState, LoadingState, NotFound } from '../ui/PageState'
import { CatalogSearch, type SearchValues } from './CatalogSearch'
import { loadDemoCatalog, type Catalog, type Recipe } from './demo'
import './catalog.css'

export function RecipePages() {
  const { id } = useParams()
  const { data, isPending, isError, refetch } = useQuery({
    queryKey: ['demo-catalog'],
    queryFn: loadDemoCatalog,
    staleTime: Infinity,
    retry: false,
  })

  if (isPending) return <LoadingState label={ru.loading} />
  if (isError) {
    return (
      <ErrorState title={ru.loadError} description={ru.loadErrorHint} onRetry={() => refetch()} />
    )
  }
  if (!id) return <CatalogPage catalog={data} />

  const recipe = data.recipes.find(item => item.id === id)
  return recipe ? <RecipePage recipe={recipe} catalog={data} /> : <NotFound />
}

function PriceSource({ catalog }: { catalog: Catalog }) {
  return (
    <p className="price-source">
      <MapPin size={16} />
      {catalog.city} · {catalog.source} · {catalog.period} · {ru.examplePrices}
    </p>
  )
}

function RecipeMeta({ recipe }: { recipe: Recipe }) {
  return (
    <div className="recipe-meta">
      <span>
        <Clock3 />
        {ru.minutes(recipe.minutes)}
      </span>
      <span>
        <UsersRound />
        {ru.servings(recipe.servings)}
      </span>
    </div>
  )
}

function PurchaseCost({ cost }: { cost: number }) {
  return (
    <p className="purchase">
      <strong>
        <ShoppingBasket />≈ {cost.toLocaleString('ru-RU')} ₽
      </strong>{' '}
      {ru.purchase}
    </p>
  )
}

function CatalogPage({ catalog }: { catalog: Catalog }) {
  const [params, setParams] = useSearchParams()
  const query = params.get('q') ?? ''
  const budget = params.get('maxPurchaseCost') ?? ''
  const descending = params.get('sort') === 'desc'
  const hasFilters = !!(query || budget)

  // В макете отбираем примеры по готовым суммам. Реальный подбор выполнит API.
  const recipes = catalog.recipes
    .filter(recipe => !budget || recipe.purchaseCost <= Number(budget))
    .filter(recipe =>
      [recipe.name, ...recipe.ingredients].some(text =>
        text.toLowerCase().includes(query.toLowerCase()),
      ),
    )
    .sort((a, b) =>
      descending ? b.purchaseCost - a.purchaseCost : a.purchaseCost - b.purchaseCost,
    )

  function applySearch(values: SearchValues) {
    const next = new URLSearchParams()
    if (values.query) next.set('q', values.query)
    if (values.budget) next.set('maxPurchaseCost', values.budget)
    if (descending) next.set('sort', 'desc')
    setParams(next)
  }

  return (
    <>
      <title>{ru.title}</title>
      <CatalogSearch values={{ query, budget }} onSearch={applySearch} />
      <section className="catalog container" aria-labelledby="recipes">
        <div className="catalog-header">
          <h2 id="recipes">{ru.recipes}</h2>
          <PriceSource catalog={catalog} />
          <div className="catalog-controls">
            {hasFilters && (
              <button
                type="button"
                className="reset"
                onClick={() => applySearch({ query: '', budget: '' })}
              >
                <X />
                {ru.search.reset}
              </button>
            )}
            <label className="sort">
              <ArrowDownUp />
              <select
                aria-label={ru.search.sort}
                value={descending ? 'desc' : 'asc'}
                onChange={event => {
                  const next = new URLSearchParams(params)
                  if (event.target.value === 'desc') next.set('sort', 'desc')
                  else next.delete('sort')
                  setParams(next)
                }}
              >
                <option value="asc">{ru.search.cheapest}</option>
                <option value="desc">{ru.search.expensive}</option>
              </select>
              <ChevronDown />
            </label>
          </div>
        </div>
        {recipes.length === 0 ? (
          <div className="empty" role="status">
            <h3>{ru.search.empty}</h3>
            <p>{ru.search.emptyHint}</p>
          </div>
        ) : (
          <ul className="recipe-grid">
            {recipes.map(recipe => (
              <li key={recipe.id}>
                <Link
                  className="recipe-card"
                  to={{ pathname: `/recipes/${recipe.id}`, search: params.toString() }}
                >
                  <img src={`/demo/${recipe.id}.webp`} width="880" height="495" alt="" />
                  <div className="recipe-info">
                    <h3>{recipe.name}</h3>
                    <RecipeMeta recipe={recipe} />
                    <div className="card-bottom">
                      <PurchaseCost cost={recipe.purchaseCost} />
                      <ArrowRight />
                    </div>
                  </div>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function RecipePage({ recipe, catalog }: { recipe: Recipe; catalog: Catalog }) {
  const { search } = useLocation()
  return (
    <article className="recipe-page container">
      <title>{`${recipe.name} · ${ru.title}`}</title>
      <Link className="back" to={{ pathname: '/', search }}>
        <ArrowLeft />
        {ru.back}
      </Link>
      <div className="recipe-overview">
        <img src={`/demo/${recipe.id}.webp`} width="880" height="495" alt="" />
        <div>
          <h1>{recipe.name}</h1>
          <RecipeMeta recipe={recipe} />
          <PurchaseCost cost={recipe.purchaseCost} />
          <PriceSource catalog={catalog} />
        </div>
      </div>
      <div className="recipe-details">
        <section>
          <h2>{ru.ingredients}</h2>
          <ul>
            {recipe.ingredients.map(item => (
              <li key={item}>{item}</li>
            ))}
          </ul>
        </section>
        <section>
          <h2>{ru.directions}</h2>
          <p>{recipe.directions}</p>
        </section>
      </div>
    </article>
  )
}
