import { ListChecks } from 'lucide-react'

export function BrandMark() {
  return (
    <span className="flex items-center gap-2">
      <span className="flex size-8 items-center justify-center rounded-sm bg-primary text-on-primary">
        <ListChecks aria-hidden="true" className="size-4" />
      </span>
      <span className="font-heading text-base font-semibold text-text">Task Manager</span>
    </span>
  )
}
