const ISO_DATE_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/

const dateFormatter = new Intl.DateTimeFormat(undefined, {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})
const dateTimeFormatter = new Intl.DateTimeFormat(undefined, {
  dateStyle: 'medium',
  timeStyle: 'short',
})

function pad(value: number): string {
  return String(value).padStart(2, '0')
}

/** Today's date as `YYYY-MM-DD` in the user's local time zone. */
export function todayLocalIsoDate(now: Date = new Date()): string {
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}

/** Today's date as `YYYY-MM-DD` in UTC: the date the backend uses to reject past due dates. */
export function todayUtcIsoDate(now: Date = new Date()): string {
  return now.toISOString().slice(0, 10)
}

/** Formats a date-only `YYYY-MM-DD` value without shifting it through a time zone. */
export function formatDate(isoDate: string): string {
  const match = ISO_DATE_PATTERN.exec(isoDate)
  if (!match) {
    return isoDate
  }
  const [, year, month, day] = match
  return dateFormatter.format(new Date(Number(year), Number(month) - 1, Number(day)))
}

/** Formats the local date of a UTC ISO 8601 timestamp, such as an account's creation time. */
export function formatDateOfTimestamp(isoDateTime: string): string {
  const date = new Date(isoDateTime)
  return Number.isNaN(date.getTime()) ? isoDateTime : dateFormatter.format(date)
}

/** Formats a UTC ISO 8601 timestamp (ending in `Z`) in the user's local time. */
export function formatDateTime(isoDateTime: string): string {
  const date = new Date(isoDateTime)
  return Number.isNaN(date.getTime()) ? isoDateTime : dateTimeFormatter.format(date)
}
