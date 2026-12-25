import { ShieldX } from 'lucide-react'
import { Link } from 'react-router-dom'
import { EmptyState } from '../components/ui/EmptyState'
import { buttonClasses } from '../components/ui/styles'
import { MinimalLayout } from '../layouts/MinimalLayout'
import { paths } from '../routes/paths'

export function ForbiddenPage() {
  return (
    <MinimalLayout>
      <EmptyState
        icon={<ShieldX />}
        title="You don't have access to this page"
        description="This area is for Admins. Your account can view the tasks assigned to you and update their status."
        action={
          <Link to={paths.home} className={buttonClasses('primary')}>
            Go to my tasks
          </Link>
        }
      />
    </MinimalLayout>
  )
}
