import { adminUser, normalUser } from '../../test/renderWithProviders'
import { canChangeStatus, isOverdue } from './taskRules'

describe('isOverdue', () => {
  const today = '2026-12-22'

  it('is true for an open task due before today', () => {
    expect(isOverdue({ dueDate: '2026-12-21', status: 'InProgress' }, today)).toBe(true)
  })

  it('is false for a task due today', () => {
    expect(isOverdue({ dueDate: today, status: 'Pending' }, today)).toBe(false)
  })

  it('is false for a completed task', () => {
    expect(isOverdue({ dueDate: '2026-01-01', status: 'Completed' }, today)).toBe(false)
  })

  it('is false without a due date', () => {
    expect(isOverdue({ dueDate: null, status: 'Pending' }, today)).toBe(false)
  })
})

describe('canChangeStatus', () => {
  it('allows an Admin on any task', () => {
    expect(canChangeStatus({ assignedToUserId: null }, adminUser)).toBe(true)
  })

  it('allows the assignee', () => {
    expect(canChangeStatus({ assignedToUserId: normalUser.id }, normalUser)).toBe(true)
  })

  it("refuses a User on someone else's task", () => {
    expect(canChangeStatus({ assignedToUserId: 'someone-else' }, normalUser)).toBe(false)
  })

  it('refuses when signed out', () => {
    expect(canChangeStatus({ assignedToUserId: normalUser.id }, null)).toBe(false)
  })
})
