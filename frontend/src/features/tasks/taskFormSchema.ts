import { z } from 'zod'
import { TASK_PRIORITIES, type SaveTaskRequest, type Task } from '../../types/task'
import { todayUtcIsoDate } from '../../utils/date'

// Limits match the backend's TaskConstraints.
export const TITLE_MAX_LENGTH = 200
export const DESCRIPTION_MAX_LENGTH = 2000

/**
 * The create/edit form. Empty strings stand for "not set" so every control stays controlled; they become
 * `null` in the request. `originalDueDate` is the saved due date when editing: like the backend, an
 * overdue task stays editable as long as its due date is left unchanged.
 */
export function createTaskFormSchema(
  originalDueDate: string | null = null,
  today: string = todayUtcIsoDate(),
) {
  return z
    .object({
      title: z
        .string()
        .trim()
        .min(1, 'Title is required.')
        .max(TITLE_MAX_LENGTH, `Title must be at most ${TITLE_MAX_LENGTH} characters.`),
      description: z
        .string()
        .trim()
        .max(
          DESCRIPTION_MAX_LENGTH,
          `Description must be at most ${DESCRIPTION_MAX_LENGTH} characters.`,
        ),
      priority: z.enum(TASK_PRIORITIES, { error: 'Choose a priority.' }),
      dueDate: z.union([z.literal(''), z.iso.date({ error: 'Enter a valid date (YYYY-MM-DD).' })]),
      categoryId: z
        .string()
        .min(1, 'Category is required.')
        .pipe(z.guid({ error: 'Choose a valid category.' })),
      assignedToUserId: z.union([z.literal(''), z.guid({ error: 'Choose a valid assignee.' })]),
    })
    .refine(
      (values) =>
        values.dueDate === '' || values.dueDate === originalDueDate || values.dueDate >= today,
      {
        // The backend compares against today's date in UTC.
        message: 'The due date cannot be in the past.',
        path: ['dueDate'],
      },
    )
}

export type TaskFormValues = z.input<ReturnType<typeof createTaskFormSchema>>
export type TaskFormOutput = z.output<ReturnType<typeof createTaskFormSchema>>

export const TASK_FORM_FIELDS = [
  'title',
  'description',
  'priority',
  'dueDate',
  'categoryId',
  'assignedToUserId',
] as const satisfies readonly (keyof TaskFormValues)[]

export const emptyTaskForm: TaskFormValues = {
  title: '',
  description: '',
  priority: 'Medium',
  dueDate: '',
  categoryId: '',
  assignedToUserId: '',
}

export function toTaskFormValues(task: Task): TaskFormValues {
  return {
    title: task.title,
    description: task.description ?? '',
    priority: task.priority,
    dueDate: task.dueDate ?? '',
    categoryId: task.categoryId,
    assignedToUserId: task.assignedToUserId ?? '',
  }
}

export function toSaveTaskRequest(values: TaskFormOutput): SaveTaskRequest {
  return {
    title: values.title,
    description: values.description === '' ? null : values.description,
    priority: values.priority,
    dueDate: values.dueDate === '' ? null : values.dueDate,
    categoryId: values.categoryId,
    assignedToUserId: values.assignedToUserId === '' ? null : values.assignedToUserId,
  }
}
