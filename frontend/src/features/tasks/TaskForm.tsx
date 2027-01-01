import { zodResolver } from '@hookform/resolvers/zod'
import { Save } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Card } from '../../components/ui/Card'
import { Input } from '../../components/ui/Input'
import { Select, type SelectOption } from '../../components/ui/Select'
import { Skeleton } from '../../components/ui/Skeleton'
import { Textarea } from '../../components/ui/Textarea'
import type { SaveTaskRequest, Task } from '../../types/task'
import { todayUtcIsoDate } from '../../utils/date'
import { applyServerErrors } from '../../utils/formErrors'
import { useAssignableUsers, useCategories } from './api'
import { PRIORITY_OPTIONS } from './taskLabels'
import {
  createTaskFormSchema,
  DESCRIPTION_MAX_LENGTH,
  emptyTaskForm,
  TASK_FORM_FIELDS,
  TITLE_MAX_LENGTH,
  toSaveTaskRequest,
  toTaskFormValues,
  type TaskFormOutput,
  type TaskFormValues,
} from './taskFormSchema'

interface TaskFormProps {
  /** The task being edited; leave out to create one. */
  task?: Task
  /** A new task's preselected assignee, e.g. from "Assign task" on the team page. Ignored when editing. */
  defaultAssigneeId?: string
  submitLabel: string
  onSubmit: (request: SaveTaskRequest) => Promise<unknown>
  onCancel: () => void
}

/** Admin only: the create/edit task form. Status is changed separately, through the status endpoint. */
export function TaskForm(props: TaskFormProps) {
  const categories = useCategories()
  const assignees = useAssignableUsers(true)

  // A select shows its saved value only if that option exists when the form starts, so wait for the lists.
  if (categories.isPending || assignees.isPending) {
    return <TaskFormSkeleton />
  }

  return <TaskFormFields {...props} categories={categories} assignees={assignees} />
}

export function TaskFormSkeleton() {
  return (
    <Card className="flex flex-col gap-6 p-6" role="status" aria-label="Loading form">
      <Skeleton className="h-10 w-full" />
      <Skeleton className="h-32 w-full" />
      <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
        <Skeleton className="h-10" />
        <Skeleton className="h-10" />
        <Skeleton className="h-10" />
        <Skeleton className="h-10" />
      </div>
    </Card>
  )
}

interface TaskFormFieldsProps extends TaskFormProps {
  categories: ReturnType<typeof useCategories>
  assignees: ReturnType<typeof useAssignableUsers>
}

function TaskFormFields({
  task,
  defaultAssigneeId,
  submitLabel,
  onSubmit,
  onCancel,
  categories,
  assignees,
}: TaskFormFieldsProps) {
  const [formErrors, setFormErrors] = useState<string[]>([])
  // The account handed over by "Assign task" (new tasks only), when it is not among the users that loaded.
  // There is no API to look an account up by id, so it cannot be verified or shown; rather than quietly
  // creating the task unassigned, the admin has to choose an assignee or confirm it stays unassigned.
  const missingRecipient =
    !task &&
    defaultAssigneeId !== undefined &&
    !assignees.data?.items.some((user) => user.id === defaultAssigneeId)
  const [recipientDecided, setRecipientDecided] = useState(!missingRecipient)
  const awaitingRecipientDecision = missingRecipient && !recipientDecided
  const originalDueDate = task?.dueDate ?? null
  const schema = useMemo(() => createTaskFormSchema(originalDueDate), [originalDueDate])

  const {
    register,
    handleSubmit,
    setError,
    clearErrors,
    setFocus,
    control,
    formState: { errors, isSubmitting },
  } = useForm<TaskFormValues, unknown, TaskFormOutput>({
    resolver: zodResolver(schema),
    defaultValues: task
      ? toTaskFormValues(task)
      : {
          ...emptyTaskForm,
          // Only someone in the list: a select cannot show a value it has no option for. Anyone else is a
          // missing recipient, which the form will not submit until the admin decides.
          assignedToUserId: missingRecipient ? '' : (defaultAssigneeId ?? ''),
        },
  })

  const submit = handleSubmit(async (values) => {
    setFormErrors([])
    if (awaitingRecipientDecision) {
      setError('assignedToUserId', {
        message: 'Choose an assignee, or confirm that the task should be created unassigned.',
      })
      setFocus('assignedToUserId')
      return
    }
    try {
      await onSubmit(toSaveTaskRequest(values))
    } catch (error) {
      setFormErrors(applyServerErrors(error, setError, TASK_FORM_FIELDS))
    }
  })

  const categoryOptions: SelectOption[] = (categories.data ?? []).map((category) => ({
    value: category.id,
    label: category.name,
  }))

  const assigneeOptions: SelectOption[] = (assignees.data?.items ?? []).map((user) => ({
    value: user.id,
    label: `${user.name} (${user.email})`,
  }))
  // Keep the current assignee selectable even if they are not on the loaded page of users.
  if (
    task?.assignedToUserId &&
    !assigneeOptions.some((option) => option.value === task.assignedToUserId)
  ) {
    assigneeOptions.unshift({
      value: task.assignedToUserId,
      label: task.assignedToName ?? 'Current assignee',
    })
  }

  let assigneeHint = 'Only accounts with the User role can be assigned.'
  if (assignees.isError) {
    assigneeHint = 'Users could not be loaded, so the assignee cannot be changed right now.'
  } else if (assignees.data && !assignees.data.complete) {
    assigneeHint = `Some users could not be loaded, so only ${assignees.data.items.length} of ${assignees.data.totalCount} are listed and some accounts may be missing.`
  } else if (assignees.data && assignees.data.totalCount > assignees.data.items.length) {
    assigneeHint = `Showing the first ${assignees.data.items.length} of ${assignees.data.totalCount} users.`
  }

  // Any choice in the select is an explicit decision, including choosing "Unassigned" after someone else.
  const decideRecipient = () => {
    setRecipientDecided(true)
    clearErrors('assignedToUserId')
  }
  const assigneeField = register('assignedToUserId', { onChange: decideRecipient })

  let missingRecipientReason =
    'could not be found among the users that loaded, so they cannot be verified'
  if (assignees.isError) {
    missingRecipientReason = 'could not be loaded, so they cannot be verified'
  } else if (assignees.data?.complete && assignees.data.totalCount <= assignees.data.items.length) {
    // Every assignable account loaded, so this one cannot be assigned tasks.
    missingRecipientReason = 'is not an account that can be assigned tasks'
  }

  const description = useWatch({ control, name: 'description' })

  return (
    <Card className="p-6">
      <form onSubmit={submit} noValidate className="flex flex-col gap-6">
        {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}

        <Input
          id="task-title"
          label="Title"
          required
          maxLength={TITLE_MAX_LENGTH}
          error={errors.title?.message}
          {...register('title')}
        />

        <Textarea
          id="task-description"
          label="Description"
          maxLength={DESCRIPTION_MAX_LENGTH}
          hint={`${description.length} / ${DESCRIPTION_MAX_LENGTH} characters`}
          error={errors.description?.message}
          {...register('description')}
        />

        <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
          <Select
            id="task-priority"
            label="Priority"
            required
            options={PRIORITY_OPTIONS}
            error={errors.priority?.message}
            {...register('priority')}
          />
          <Input
            id="task-due-date"
            label="Due date"
            type="date"
            min={task ? undefined : todayUtcIsoDate()}
            hint="Optional."
            error={errors.dueDate?.message}
            {...register('dueDate')}
          />
          <Select
            id="task-category"
            label="Category"
            required
            placeholder="Select a category"
            options={categoryOptions}
            disabled={categories.isError}
            hint={
              categories.isError
                ? 'Categories could not be loaded. Reload the page to try again.'
                : undefined
            }
            error={errors.categoryId?.message}
            {...register('categoryId')}
          />
          <Select
            id="task-assignee"
            label="Assignee"
            placeholder="Unassigned"
            options={assigneeOptions}
            disabled={assignees.isError}
            hint={assigneeHint}
            error={errors.assignedToUserId?.message}
            {...assigneeField}
          />
        </div>

        {awaitingRecipientDecision && (
          <Alert tone="info">
            <p>
              The team member chosen for this task {missingRecipientReason}. The task is currently
              unassigned: choose an assignee, or confirm that it should be created unassigned.
            </p>
            <Button variant="secondary" size="sm" className="mt-2" onClick={decideRecipient}>
              Create unassigned
            </Button>
          </Alert>
        )}

        <div className="flex flex-col-reverse gap-2 border-t border-border pt-6 sm:flex-row sm:justify-end">
          <Button variant="secondary" onClick={onCancel} disabled={isSubmitting}>
            Cancel
          </Button>
          <Button
            type="submit"
            loading={isSubmitting}
            icon={<Save aria-hidden="true" className="size-4" />}
          >
            {submitLabel}
          </Button>
        </div>
      </form>
    </Card>
  )
}
