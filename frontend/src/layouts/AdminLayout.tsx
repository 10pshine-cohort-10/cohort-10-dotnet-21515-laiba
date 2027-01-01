import {
  ClipboardList,
  FolderKanban,
  LayoutDashboard,
  SquarePlus,
  UserCog,
  UserRound,
  Users,
} from 'lucide-react'
import { paths } from '../routes/paths'
import { activeWithin, type NavSection } from './navigation'
import { PortalLayout } from './PortalLayout'

const sections: NavSection[] = [
  {
    label: 'Workspace',
    items: [
      {
        to: paths.admin.dashboard,
        label: 'Overview',
        icon: LayoutDashboard,
        isActive: activeWithin(paths.admin.dashboard),
      },
      {
        to: paths.admin.tasks,
        label: 'All tasks',
        icon: ClipboardList,
        // The list and every task's pages, except "Create task", which has its own entry.
        isActive: (path) => activeWithin(paths.admin.tasks)(path) && path !== paths.admin.newTask,
      },
      {
        to: paths.admin.newTask,
        label: 'Create task',
        icon: SquarePlus,
        isActive: (path) => path === paths.admin.newTask,
      },
    ],
  },
  {
    label: 'Organization',
    items: [
      {
        to: paths.admin.team,
        label: 'Team members',
        icon: Users,
        isActive: activeWithin(paths.admin.team),
      },
      {
        to: paths.admin.users,
        label: 'User management',
        icon: UserCog,
        isActive: activeWithin(paths.admin.users),
      },
      {
        to: paths.admin.categories,
        label: 'Categories',
        icon: FolderKanban,
        isActive: activeWithin(paths.admin.categories),
      },
    ],
  },
  {
    label: 'Account',
    items: [
      {
        to: paths.admin.profile,
        label: 'Profile',
        icon: UserRound,
        isActive: activeWithin(paths.admin.profile),
      },
    ],
  },
]

export function AdminLayout() {
  return <PortalLayout portalLabel="Admin console" sections={sections} />
}
