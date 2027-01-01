import { ClipboardList, UserRound } from 'lucide-react'
import { paths } from '../routes/paths'
import { activeWithin, type NavSection } from './navigation'
import { PortalLayout } from './PortalLayout'

const sections: NavSection[] = [
  {
    label: 'Workspace',
    items: [
      {
        to: paths.member.tasks,
        label: 'My tasks',
        icon: ClipboardList,
        isActive: activeWithin(paths.member.tasks),
      },
    ],
  },
  {
    label: 'Account',
    items: [
      {
        to: paths.member.profile,
        label: 'Profile',
        icon: UserRound,
        isActive: activeWithin(paths.member.profile),
      },
    ],
  },
]

export function MemberLayout() {
  return <PortalLayout portalLabel="My workspace" sections={sections} />
}
