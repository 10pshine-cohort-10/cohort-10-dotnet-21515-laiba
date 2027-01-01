import { CheckCircle2, ListChecks } from 'lucide-react'
import { Suspense } from 'react'
import { Outlet } from 'react-router-dom'
import { Spinner } from '../components/ui/Spinner'
import { BrandMark } from './BrandMark'

const highlights = [
  'Admins plan work, assign it to team members and follow progress from one overview.',
  'Team members see exactly the tasks assigned to them and keep their status up to date.',
  'Priorities, due dates and categories keep every task clear and accountable.',
]

export function AuthLayout() {
  return (
    <div className="grid min-h-svh bg-bg lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)]">
      {/* Product introduction, on wide screens only */}
      <aside className="hidden flex-col justify-between bg-primary p-12 text-on-primary lg:flex">
        <span className="flex items-center gap-2">
          <span className="flex size-8 items-center justify-center rounded-sm bg-on-primary/15">
            <ListChecks aria-hidden="true" className="size-4" />
          </span>
          <span className="font-heading text-base font-semibold">Task Manager</span>
        </span>
        <div className="max-w-md">
          <h2 className="font-heading text-3xl leading-tight font-semibold tracking-tight">
            Plan, assign and deliver your team's work.
          </h2>
          <ul className="mt-8 flex flex-col gap-4">
            {highlights.map((text) => (
              <li key={text} className="flex gap-3 text-sm leading-6 text-on-primary/85">
                <CheckCircle2 aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
                {text}
              </li>
            ))}
          </ul>
        </div>
        <p className="text-xs text-on-primary/70">Task Management System</p>
      </aside>

      <div className="flex flex-col items-center justify-center px-4 py-12 sm:px-8">
        <div className="mb-8 lg:hidden">
          <BrandMark />
        </div>
        <main className="w-full max-w-sm">
          <Suspense
            fallback={<Spinner label="Loading page" className="flex justify-center py-12" />}
          >
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}
