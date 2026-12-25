import { useRouteError } from 'react-router-dom'
import { ErrorState } from '../components/ui/ErrorState'

/**
 * Shown when a page fails to render or its code fails to download (for example after a new version is
 * deployed while the app is open). Reloading fetches the current version.
 */
export function RouteErrorPage() {
  const error = useRouteError()
  const failedToLoad =
    error instanceof TypeError && /dynamically imported module|import/i.test(error.message)

  return (
    <ErrorState
      title={failedToLoad ? 'This page could not be loaded' : 'Something went wrong'}
      message={
        failedToLoad
          ? 'A newer version of the app may be available, or the connection dropped. Reload to try again.'
          : 'An unexpected error occurred while showing this page. Reload to try again.'
      }
      onRetry={() => window.location.reload()}
    />
  )
}
