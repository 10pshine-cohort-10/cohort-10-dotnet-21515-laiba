import { ArrowRight, ClipboardList, Plus, UserPlus, Users } from 'lucide-react'
import { useMemo } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../components/ui/Alert'
import { EmptyState } from '../components/ui/EmptyState'
import { ErrorState } from '../components/ui/ErrorState'
import { buttonClasses } from '../components/ui/styles'
import { DashboardSkeleton } from '../features/dashboard/DashboardSkeleton'
import { LatestAssignments } from '../features/dashboard/LatestAssignments'
import { OverviewLimitNotice } from '../features/dashboard/OverviewLimitNotice'
import { Panel } from '../features/dashboard/Panel'
import { PriorityBreakdown } from '../features/dashboard/PriorityBreakdown'
import { RecentTasksTable } from '../features/dashboard/RecentTasksTable'
import { StatCard } from '../features/dashboard/StatCard'
import { StatusChart } from '../features/dashboard/StatusChart'
import { TaskStatCards } from '../features/dashboard/TaskStatCards'
import {
  latestAssignments,
  recentTasks,
  summarizeTasks,
  teamWorkload,
  workloadByAssignee,
} from '../features/dashboard/taskStats'
import { WorkloadTable } from '../features/dashboard/WorkloadTable'
import { useAssignableUsers, useTaskOverview } from '../features/tasks/api'
import { PageHeader } from '../layouts/PageHeader'
import { paths } from '../routes/paths'

const WORKLOAD_ROWS = 6

function viewAll(to: string, label: string) {
  return (
    <Link
      to={to}
      className="inline-flex items-center gap-1 text-xs font-medium text-primary hover:underline"
    >
      {label}
      <ArrowRight aria-hidden="true" className="size-3" />
    </Link>
  )
}

export function AdminDashboardPage() {
  const overview = useTaskOverview()
  const members = useAssignableUsers(true)

  const stats = useMemo(() => {
    if (!overview.data) {
      return null
    }
    const { tasks } = overview.data
    return {
      summary: summarizeTasks(tasks),
      recent: recentTasks(tasks),
      assignments: latestAssignments(tasks),
      workloads: workloadByAssignee(tasks),
    }
  }, [overview.data])

  const createButton = (
    <Link to={paths.admin.newTask} className={buttonClasses('primary')}>
      <Plus aria-hidden="true" className="size-4" />
      Create task
    </Link>
  )

  let content
  if (overview.isPending) {
    content = <DashboardSkeleton cards={6} />
  } else if (overview.isError || !stats) {
    content = (
      <ErrorState
        title="The overview could not be loaded"
        message={overview.error?.message ?? 'Please try again.'}
        onRetry={() => void overview.refetch()}
        retrying={overview.isFetching}
      />
    )
  } else {
    const { summary } = stats
    const statusLink = (status: string) => `${paths.admin.tasks}?status=${status}`
    // The count and the ranking both describe the one list of assignable accounts (role User).
    const directory = members.data
    const partial = directory !== undefined && !directory.complete
    // With pages missing, only the accounts that loaded are counted: the same ones the ranking covers.
    const memberCount = directory ? (partial ? directory.items.length : directory.totalCount) : 0
    const workloadRows = directory
      ? teamWorkload(directory.items, stats.workloads).slice(0, WORKLOAD_ROWS)
      : []
    let workloadDescription = 'Tasks per team member, busiest first'
    if (partial) {
      workloadDescription = `Tasks per team member, busiest first, among the ${directory.items.length.toLocaleString()} members that loaded`
    } else if (directory && directory.totalCount > directory.items.length) {
      // Complete up to the page limit: there are more members than the list reads.
      workloadDescription = `Tasks per team member, busiest first, among the first ${directory.items.length.toLocaleString()} of ${directory.totalCount.toLocaleString()} members`
    }
    let memberDescription = 'Accounts that can be assigned tasks'
    if (members.isPending) {
      memberDescription = 'Loading…'
    } else if (partial) {
      memberDescription = `Loaded so far; ${(directory.totalCount - directory.items.length).toLocaleString()} could not be loaded`
    }

    content = (
      <div className="flex flex-col gap-6">
        <OverviewLimitNotice overview={overview.data} />

        <section
          aria-label="Key figures"
          className="grid grid-cols-2 gap-4 md:grid-cols-3 xl:grid-cols-6"
        >
          <TaskStatCards summary={summary} statusLink={statusLink} />
          {members.isError ? (
            <StatCard
              label="Team members"
              value={0}
              icon={Users}
              description="Members could not be loaded"
            />
          ) : (
            <StatCard
              label="Team members"
              value={memberCount}
              icon={Users}
              tone="primary"
              description={memberDescription}
              to={paths.admin.team}
              linkLabel="View team members"
            />
          )}
        </section>

        {summary.total === 0 ? (
          <Panel title="Get started">
            <EmptyState
              icon={<ClipboardList />}
              title="No tasks yet"
              description="Create the first task and assign it to a team member. Figures and charts appear here as work is added."
              action={createButton}
            />
          </Panel>
        ) : (
          <>
            <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
              <Panel title="Status distribution" description="All tasks by their current status">
                <StatusChart summary={summary} />
              </Panel>
              <Panel title="Priority distribution" description="All tasks by priority">
                <PriorityBreakdown summary={summary} />
              </Panel>
              <Panel title="Quick actions" description="Common Admin tasks">
                <div className="flex flex-col gap-2">
                  <Link
                    to={paths.admin.newTask}
                    className={buttonClasses('primary', 'md', 'justify-start')}
                  >
                    <UserPlus aria-hidden="true" className="size-4" />
                    Create and assign a task
                  </Link>
                  <Link
                    to={paths.admin.tasks}
                    className={buttonClasses('secondary', 'md', 'justify-start')}
                  >
                    <ClipboardList aria-hidden="true" className="size-4" />
                    Review all tasks
                  </Link>
                  <Link
                    to={paths.admin.team}
                    className={buttonClasses('secondary', 'md', 'justify-start')}
                  >
                    <Users aria-hidden="true" className="size-4" />
                    See team workload
                  </Link>
                </div>
                <dl className="mt-6 grid grid-cols-2 gap-4 border-t border-border pt-4">
                  <div>
                    <dt className="text-xs text-text-muted">Unassigned</dt>
                    <dd className="mt-0.5 text-lg font-semibold text-text tabular-nums">
                      {summary.unassigned}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-xs text-text-muted">Completion rate</dt>
                    <dd className="mt-0.5 text-lg font-semibold text-text tabular-nums">
                      {Math.round((summary.byStatus.Completed / summary.total) * 100)}%
                    </dd>
                  </div>
                </dl>
              </Panel>
            </div>

            <div className="grid grid-cols-1 gap-6 xl:grid-cols-3">
              <Panel
                title="Recent tasks"
                description="Newest tasks first"
                action={viewAll(paths.admin.tasks, 'View all tasks')}
                className="xl:col-span-2"
                flush
              >
                <RecentTasksTable tasks={stats.recent} returnTo={paths.admin.dashboard} />
              </Panel>
              <Panel title="Recently assigned" description="Newest tasks with an assignee" flush>
                {stats.assignments.length > 0 ? (
                  <LatestAssignments tasks={stats.assignments} returnTo={paths.admin.dashboard} />
                ) : (
                  <p className="px-5 py-6 text-sm text-text-muted">
                    No task has been assigned yet.
                  </p>
                )}
              </Panel>
            </div>
          </>
        )}

        <Panel
          title="Team workload"
          description={workloadDescription}
          action={viewAll(paths.admin.team, 'View all members')}
          flush
        >
          {members.isPending && (
            <p className="px-5 py-6 text-sm text-text-muted">Loading team members…</p>
          )}
          {members.isError && (
            <ErrorState
              title="Team members could not be loaded"
              message={members.error.message}
              onRetry={() => void members.refetch()}
              retrying={members.isFetching}
            />
          )}
          {partial && (
            <Alert tone="info" className="m-5 mb-0">
              Some team members could not be loaded, so they are missing from this ranking and from
              the member count. Reload the page to try again.
            </Alert>
          )}
          {members.data &&
            (workloadRows.length > 0 ? (
              <WorkloadTable rows={workloadRows} />
            ) : (
              <EmptyState
                icon={<Users />}
                title="No team members yet"
                description="People who register get the User role and appear here, ready to be assigned tasks."
              />
            ))}
        </Panel>
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title="Overview"
        description="Workload, progress and recent activity across the workspace."
        actions={createButton}
      />
      {content}
    </div>
  )
}
