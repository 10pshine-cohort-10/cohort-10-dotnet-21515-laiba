import type { Category } from '../../types/category'
import type { Task } from '../../types/task'

export interface CategoryStats {
  category: Category
  total: number
  open: number
  completed: number
}

/** Tasks per category, in the categories' own order. */
export function tasksByCategory(categories: Category[], tasks: Task[]): CategoryStats[] {
  const stats = new Map(
    categories.map((category) => [category.id, { category, total: 0, open: 0, completed: 0 }]),
  )
  for (const task of tasks) {
    const entry = stats.get(task.categoryId)
    if (!entry) continue
    entry.total += 1
    if (task.status === 'Completed') {
      entry.completed += 1
    } else {
      entry.open += 1
    }
  }
  return [...stats.values()]
}
