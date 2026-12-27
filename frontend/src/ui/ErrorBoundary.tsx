import { Component, type ReactNode } from 'react'
import { ru } from '../ru'
import { ErrorState } from './PageState'

export class ErrorBoundary extends Component<{ children: ReactNode }> {
  state = { failed: false }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  render() {
    if (this.state.failed) {
      return (
        <ErrorState
          title={ru.renderError}
          description={ru.renderErrorHint}
          onRetry={() => this.setState({ failed: false })}
        />
      )
    }

    return this.props.children
  }
}
