import { Compass } from 'lucide-react'
import { Link } from 'react-router-dom'
import { EmptyState } from '../components/ui/EmptyState'
import { buttonClasses } from '../components/ui/styles'
import { MinimalLayout } from '../layouts/MinimalLayout'
import { paths } from '../routes/paths'

export function NotFoundPage() {
  return (
    <MinimalLayout>
      <EmptyState
        icon={<Compass />}
        title="Page not found"
        description="The address may be mistyped, or the page has moved."
        action={
          <Link to={paths.home} className={buttonClasses('primary')}>
            Go to home
          </Link>
        }
      />
    </MinimalLayout>
  )
}
