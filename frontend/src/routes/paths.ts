import type { Role } from '../types/user'

export const paths = {
  home: '/',
  login: '/login',
  register: '/register',
  forgotPassword: '/forgot-password',
  // Built by the backend's account emails (AccountEmailSender); keep the two in step.
  resetPassword: '/reset-password',
  confirmEmail: '/confirm-email',
  admin: {
    dashboard: '/admin/dashboard',
    tasks: '/admin/tasks',
    newTask: '/admin/tasks/new',
    taskDetail: (id: string) => `/admin/tasks/${id}`,
    editTask: (id: string) => `/admin/tasks/${id}/edit`,
    team: '/admin/team',
    users: '/admin/users',
    categories: '/admin/categories',
    profile: '/admin/profile',
  },
  member: {
    tasks: '/my-tasks',
    taskDetail: (id: string) => `/my-tasks/${id}`,
    profile: '/profile',
  },
} as const

const ADMIN_AREA = '/admin'

/** Where each role starts: the Admin overview, or a User's own tasks. */
export function homePath(role: Role): string {
  return role === 'Admin' ? paths.admin.dashboard : paths.member.tasks
}

export function isAdminPath(path: string): boolean {
  return (
    path === ADMIN_AREA || path.startsWith(`${ADMIN_AREA}/`) || path.startsWith(`${ADMIN_AREA}?`)
  )
}

/** The task list of the signed-in user's portal. */
export function taskListPath(isAdmin: boolean): string {
  return isAdmin ? paths.admin.tasks : paths.member.tasks
}

/** A task's page in the signed-in user's portal. */
export function taskDetailPath(id: string, isAdmin: boolean): string {
  return isAdmin ? paths.admin.taskDetail(id) : paths.member.taskDetail(id)
}

export function profilePath(isAdmin: boolean): string {
  return isAdmin ? paths.admin.profile : paths.member.profile
}

/** Router state used to come back to where the user was (the task list with its filters, a guarded page). */
export interface ReturnState {
  from?: string
}

export function returnPath(state: unknown, fallback: string): string {
  if (
    typeof state === 'object' &&
    state !== null &&
    'from' in state &&
    typeof state.from === 'string'
  ) {
    // Only same-app paths: never an absolute or protocol-relative URL (browsers read "/\\" as "//"). Browsers
    // also drop tabs and line breaks from a URL, so "/\t/evil.example" would become "//evil.example".
    if (
      !/[\t\n\r]/.test(state.from) &&
      state.from.startsWith('/') &&
      !state.from.startsWith('//') &&
      !state.from.startsWith('/\\')
    ) {
      return state.from
    }
  }
  return fallback
}
