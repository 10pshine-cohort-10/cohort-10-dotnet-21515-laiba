/** One page of a list endpoint (`PagedResult<T>` on the backend). */
export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

/** RFC 7807 body the backend returns for every error. `errors` is only present on validation `400`s. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}
