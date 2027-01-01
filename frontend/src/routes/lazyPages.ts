import { lazy } from 'react'

// Pages load on demand, so heavy libraries (zod and react-hook-form for the forms, recharts for the
// overview) are only downloaded with the pages that use them. The layouts show a spinner while a page loads.
export const LoginPage = lazy(() =>
  import('../pages/LoginPage').then((m) => ({ default: m.LoginPage })),
)
export const RegisterPage = lazy(() =>
  import('../pages/RegisterPage').then((m) => ({ default: m.RegisterPage })),
)
export const AdminDashboardPage = lazy(() =>
  import('../pages/AdminDashboardPage').then((m) => ({ default: m.AdminDashboardPage })),
)
export const AdminTasksPage = lazy(() =>
  import('../pages/AdminTasksPage').then((m) => ({ default: m.AdminTasksPage })),
)
export const TaskDetailPage = lazy(() =>
  import('../pages/TaskDetailPage').then((m) => ({ default: m.TaskDetailPage })),
)
export const NewTaskPage = lazy(() =>
  import('../pages/NewTaskPage').then((m) => ({ default: m.NewTaskPage })),
)
export const EditTaskPage = lazy(() =>
  import('../pages/EditTaskPage').then((m) => ({ default: m.EditTaskPage })),
)
export const TeamPage = lazy(() =>
  import('../pages/TeamPage').then((m) => ({ default: m.TeamPage })),
)
export const CategoriesPage = lazy(() =>
  import('../pages/CategoriesPage').then((m) => ({ default: m.CategoriesPage })),
)
export const MyTasksPage = lazy(() =>
  import('../pages/MyTasksPage').then((m) => ({ default: m.MyTasksPage })),
)
export const ProfilePage = lazy(() =>
  import('../pages/ProfilePage').then((m) => ({ default: m.ProfilePage })),
)
export const ForgotPasswordPage = lazy(() =>
  import('../pages/ForgotPasswordPage').then((m) => ({ default: m.ForgotPasswordPage })),
)
export const ResetPasswordPage = lazy(() =>
  import('../pages/ResetPasswordPage').then((m) => ({ default: m.ResetPasswordPage })),
)
export const ConfirmEmailPage = lazy(() =>
  import('../pages/ConfirmEmailPage').then((m) => ({ default: m.ConfirmEmailPage })),
)
export const UserManagementPage = lazy(() =>
  import('../pages/UserManagementPage').then((m) => ({ default: m.UserManagementPage })),
)
