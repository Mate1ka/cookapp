import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BookOpen, Heart, LayoutGrid, UserRound } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { BrowserRouter, Link, NavLink, Outlet, Route, Routes, useLocation } from 'react-router'
import { RecipePages } from './catalog/RecipePages'
import { ErrorBoundary } from './ui/ErrorBoundary'
import { NotFound, PageState } from './ui/PageState'
import { ru } from './ru'

function Layout() {
  const { pathname } = useLocation()
  const main = useRef<HTMLElement>(null)
  const previousPath = useRef(pathname)

  useEffect(() => {
    if (previousPath.current !== pathname) {
      previousPath.current = pathname
      main.current?.focus({ preventScroll: true })
      window.scrollTo(0, 0)
    }
  }, [pathname])

  return (
    <>
      <a className="skip-link button" href="#content">
        {ru.skip}
      </a>
      <header className="site-header">
        <div className="container header-content">
          <Link className="brand" to="/">
            <img src="/pot.svg" width="56" height="40" alt="" />
            {ru.title}
          </Link>
          <nav aria-label={ru.navigation}>
            <NavLink to="/">
              <LayoutGrid />
              {ru.catalog}
            </NavLink>
            <NavLink to="/my-recipes">
              <BookOpen />
              {ru.myRecipes}
            </NavLink>
            <NavLink to="/favorites">
              <Heart />
              {ru.favorites}
            </NavLink>
          </nav>
          <NavLink className="login-link" to="/login">
            <UserRound />
            {ru.login}
          </NavLink>
        </div>
      </header>
      <main id="content" tabIndex={-1} ref={main}>
        <ErrorBoundary key={pathname}>
          <Outlet />
        </ErrorBoundary>
      </main>
    </>
  )
}

export default function App() {
  const [queryClient] = useState(() => new QueryClient())

  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route index element={<RecipePages />} />
            <Route path="recipes/:id" element={<RecipePages />} />
            <Route
              path="my-recipes"
              element={
                <PageState icon={BookOpen} title={ru.myRecipes} description={ru.myRecipesHint} />
              }
            />
            <Route
              path="favorites"
              element={
                <PageState icon={Heart} title={ru.favorites} description={ru.favoritesHint} />
              }
            />
            <Route
              path="login"
              element={
                <PageState icon={UserRound} title={ru.account} description={ru.accountHint} />
              }
            />
            <Route path="*" element={<NotFound />} />
          </Route>
        </Routes>
      </BrowserRouter>
    </QueryClientProvider>
  )
}
