import { CircleAlert, LoaderCircle, RotateCw, type LucideIcon } from 'lucide-react'
import { Link } from 'react-router'
import { ru } from '../ru'

type PageStateProps = {
  title: string
  description: string
  icon?: LucideIcon
  onRetry?: () => void
}

export function PageState({ title, description, icon: Icon, onRetry }: PageStateProps) {
  return (
    <section className="page-state container">
      <title>{`${title} · ${ru.title}`}</title>
      {Icon && <Icon size={48} />}
      <div role={onRetry ? 'alert' : undefined}>
        <h1>{title}</h1>
        <p>{description}</p>
      </div>
      {onRetry ? (
        <button type="button" className="button" onClick={onRetry}>
          <RotateCw />
          {ru.retry}
        </button>
      ) : (
        <Link className="button" to="/">
          {ru.back}
        </Link>
      )}
    </section>
  )
}

export function NotFound() {
  return <PageState title={`404 · ${ru.notFound}`} description={ru.notFoundHint} />
}

export function LoadingState({ label }: { label: string }) {
  return (
    <div className="page-state container" role="status">
      <title>{ru.title}</title>
      <LoaderCircle size={36} className="spinner" />
      {label}
    </div>
  )
}

export function ErrorState({
  title,
  description,
  onRetry,
}: Required<Omit<PageStateProps, 'icon'>>) {
  return <PageState icon={CircleAlert} title={title} description={description} onRetry={onRetry} />
}
