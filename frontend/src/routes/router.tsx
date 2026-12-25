import { createBrowserRouter, Navigate, type RouteObject } from 'react-router-dom'
import { AdminLayout } from '../layouts/AdminLayout'
import { AuthLayout } from '../layouts/AuthLayout'
import { MemberLayout } from '../layouts/MemberLayout'
import { NotFoundPage } from '../pages/NotFoundPage'
import { RouteErrorPage } from '../pages/RouteErrorPage'
import { GuestOnly, RequireAdmin, RequireAuth, RequireMember, RoleHome } from './guards'
import {
  AdminDashboardPage,
  AdminTasksPage,
  CategoriesPage,
  ConfirmEmailPage,
  EditTaskPage,
  ForgotPasswordPage,
  LoginPage,
  MyTasksPage,
  NewTaskPage,
  ProfilePage,
  RegisterPage,
  ResetPasswordPage,
  TaskDetailPage,
  TeamPage,
  UserManagementPage,
} from './lazyPages'
import { paths } from './paths'

/** Pages under a layout. A pathless parent carries the error boundary, so an error replaces only the page. */
function pagesIn(layout: RouteObject['element'], pages: RouteObject[]): RouteObject {
  return { element: layout, children: [{ errorElement: <RouteErrorPage />, children: pages }] }
}

export const routes: RouteObject[] = [
  {
    element: <GuestOnly />,
    children: [
      pagesIn(<AuthLayout />, [
        { path: paths.login, element: <LoginPage /> },
        { path: paths.register, element: <RegisterPage /> },
        { path: paths.forgotPassword, element: <ForgotPasswordPage /> },
      ]),
    ],
  },
  // Emailed links: they work whether or not someone is signed in in this browser.
  pagesIn(<AuthLayout />, [
    { path: paths.resetPassword, element: <ResetPasswordPage /> },
    { path: paths.confirmEmail, element: <ConfirmEmailPage /> },
  ]),
  {
    element: <RequireAuth />,
    children: [
      { path: paths.home, element: <RoleHome /> },
      {
        // The Admin portal. Every action in it is also authorized by the backend.
        element: <RequireAdmin />,
        children: [
          pagesIn(<AdminLayout />, [
            { path: '/admin', element: <Navigate to={paths.admin.dashboard} replace /> },
            { path: paths.admin.dashboard, element: <AdminDashboardPage /> },
            { path: paths.admin.tasks, element: <AdminTasksPage /> },
            { path: paths.admin.newTask, element: <NewTaskPage /> },
            { path: '/admin/tasks/:id', element: <TaskDetailPage /> },
            { path: '/admin/tasks/:id/edit', element: <EditTaskPage /> },
            { path: paths.admin.team, element: <TeamPage /> },
            { path: paths.admin.users, element: <UserManagementPage /> },
            { path: paths.admin.categories, element: <CategoriesPage /> },
            { path: paths.admin.profile, element: <ProfilePage /> },
          ]),
        ],
      },
      {
        // The member portal: a User's own tasks, as the backend scopes them.
        element: <RequireMember />,
        children: [
          pagesIn(<MemberLayout />, [
            { path: paths.member.tasks, element: <MyTasksPage /> },
            { path: '/my-tasks/:id', element: <TaskDetailPage /> },
            { path: paths.member.profile, element: <ProfilePage /> },
          ]),
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]

export const router = createBrowserRouter(routes)
