import { assignableUsers } from '../../test/mockApi'
import { makeTask } from '../../test/renderWithProviders'
import {
  latestAssignments,
  percent,
  recentTasks,
  summarizeTasks,
  teamWorkload,
  workloadByAssignee,
} from './taskStats'

const TODAY = '2026-12-22'
const [uma, sam] = assignableUsers

const tasks = [
  makeTask({
    id: 't1',
    status: 'Pending',
    priority: 'High',
    dueDate: '2026-12-01',
    createdAtUtc: '2026-12-05T10:00:00Z',
  }),
  makeTask({
    id: 't2',
    status: 'InProgress',
    priority: 'Medium',
    dueDate: '2026-12-22',
    createdAtUtc: '2026-12-04T10:00:00Z',
  }),
  makeTask({
    id: 't3',
    status: 'Completed',
    priority: 'Low',
    dueDate: '2026-01-01',
    assignedToUserId: sam.id,
    assignedToName: sam.name,
    createdAtUtc: '2026-12-03T10:00:00Z',
  }),
  makeTask({
    id: 't4',
    status: 'Pending',
    priority: 'High',
    dueDate: null,
    assignedToUserId: null,
    assignedToName: null,
    createdAtUtc: '2026-12-06T10:00:00Z',
  }),
]

describe('summarizeTasks', () => {
  it('counts tasks by status and priority, and overdue and unassigned tasks', () => {
    expect(summarizeTasks(tasks, TODAY)).toEqual({
      total: 4,
      byStatus: { Pending: 2, InProgress: 1, Completed: 1 },
      byPriority: { Low: 1, Medium: 1, High: 2 },
      // Due before today and not completed; due today is not overdue yet, completed never is.
      overdue: 1,
      unassigned: 1,
    })
  })

  it('handles no tasks', () => {
    expect(summarizeTasks([], TODAY).total).toBe(0)
  })
})

describe('recentTasks and latestAssignments', () => {
  it('lists the newest tasks first', () => {
    expect(recentTasks(tasks, 3).map((task) => task.id)).toEqual(['t4', 't1', 't2'])
  })

  it('lists only tasks with an assignee', () => {
    expect(latestAssignments(tasks).map((task) => task.id)).toEqual(['t1', 't2', 't3'])
  })
})

describe('workload', () => {
  it('counts open, in-progress, overdue and completed tasks per assignee', () => {
    const workloads = workloadByAssignee(tasks, TODAY)

    expect(workloads.get(uma.id)).toEqual({
      open: 2,
      inProgress: 1,
      completed: 0,
      overdue: 1,
      total: 2,
    })
    expect(workloads.get(sam.id)).toEqual({
      open: 0,
      inProgress: 0,
      completed: 1,
      overdue: 0,
      total: 1,
    })
  })

  it('includes members without tasks and puts the busiest first', () => {
    const idle = { ...sam, id: 'b0000000-0000-4000-8000-000000000009', name: 'Ida Idle' }
    const rows = teamWorkload([idle, sam, uma], workloadByAssignee(tasks, TODAY))

    expect(rows.map((row) => [row.member.name, row.open])).toEqual([
      ['Uma User', 2],
      ['Ida Idle', 0],
      ['Sam Second', 0],
    ])
  })
})

describe('percent', () => {
  it('rounds to a whole percentage and handles zero', () => {
    expect(percent(1, 3)).toBe('33%')
    expect(percent(0, 0)).toBe('0%')
  })
})
