import { makeTask } from '../../test/renderWithProviders'
import {
  createTaskFormSchema,
  emptyTaskForm,
  toSaveTaskRequest,
  toTaskFormValues,
  type TaskFormValues,
} from './taskFormSchema'

const TODAY = '2026-12-22'
const CATEGORY_ID = '6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a01'
const valid: TaskFormValues = { ...emptyTaskForm, title: 'Write report', categoryId: CATEGORY_ID }

function errorsFor(values: Partial<TaskFormValues>, originalDueDate: string | null = null) {
  const result = createTaskFormSchema(originalDueDate, TODAY).safeParse({ ...valid, ...values })
  return result.success
    ? {}
    : Object.fromEntries(result.error.issues.map((issue) => [issue.path.join('.'), issue.message]))
}

describe('createTaskFormSchema', () => {
  it('accepts a minimal task', () => {
    expect(errorsFor({})).toEqual({})
  })

  it('requires a title, and trims it', () => {
    expect(errorsFor({ title: '   ' })).toEqual({ title: 'Title is required.' })
  })

  it('limits the title to 200 and the description to 2000 characters', () => {
    expect(errorsFor({ title: 'a'.repeat(201), description: 'b'.repeat(2001) })).toEqual({
      title: 'Title must be at most 200 characters.',
      description: 'Description must be at most 2000 characters.',
    })
    expect(errorsFor({ title: 'a'.repeat(200), description: 'b'.repeat(2000) })).toEqual({})
  })

  it('requires a category', () => {
    expect(errorsFor({ categoryId: '' })).toEqual({ categoryId: 'Category is required.' })
  })

  it('rejects an unknown priority', () => {
    expect(errorsFor({ priority: 'Urgent' as TaskFormValues['priority'] })).toEqual({
      priority: 'Choose a priority.',
    })
  })

  it('accepts no assignee or a valid id, and rejects anything else', () => {
    expect(errorsFor({ assignedToUserId: '' })).toEqual({})
    expect(errorsFor({ assignedToUserId: CATEGORY_ID })).toEqual({})
    expect(errorsFor({ assignedToUserId: 'jane' })).toEqual({
      assignedToUserId: 'Choose a valid assignee.',
    })
  })

  it('accepts only YYYY-MM-DD due dates', () => {
    expect(errorsFor({ dueDate: '2026-12-31' })).toEqual({})
    expect(errorsFor({ dueDate: '31/12/2026' })).toEqual({
      dueDate: 'Enter a valid date (YYYY-MM-DD).',
    })
  })

  it('rejects a past due date, but accepts today', () => {
    expect(errorsFor({ dueDate: '2026-12-21' })).toEqual({
      dueDate: 'The due date cannot be in the past.',
    })
    expect(errorsFor({ dueDate: TODAY })).toEqual({})
  })

  it('keeps an overdue task editable while its due date is unchanged', () => {
    expect(errorsFor({ dueDate: '2026-01-10' }, '2026-01-10')).toEqual({})
    expect(errorsFor({ dueDate: '2026-01-11' }, '2026-01-10')).toEqual({
      dueDate: 'The due date cannot be in the past.',
    })
  })
})

describe('toSaveTaskRequest', () => {
  it('sends empty optional fields as null', () => {
    expect(toSaveTaskRequest(createTaskFormSchema(null, TODAY).parse(valid))).toEqual({
      title: 'Write report',
      description: null,
      priority: 'Medium',
      dueDate: null,
      categoryId: CATEGORY_ID,
      assignedToUserId: null,
    })
  })

  it('round-trips a task', () => {
    const task = makeTask({ categoryId: CATEGORY_ID })

    expect(
      toSaveTaskRequest(createTaskFormSchema(task.dueDate, TODAY).parse(toTaskFormValues(task))),
    ).toEqual({
      title: task.title,
      description: task.description,
      priority: task.priority,
      dueDate: task.dueDate,
      categoryId: task.categoryId,
      assignedToUserId: task.assignedToUserId,
    })
  })
})
