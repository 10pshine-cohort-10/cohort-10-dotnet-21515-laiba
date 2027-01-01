/**
 * Up to two letters for an avatar: the first and last word's initials, or a one-word name's first two. Counts
 * Unicode code points, so a character outside the Basic Multilingual Plane (such as an emoji) is never split.
 */
export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  const firstOf = (word: string) => Array.from(word)[0] ?? ''
  const letters =
    parts.length > 1
      ? firstOf(parts[0]) + firstOf(parts[parts.length - 1])
      : Array.from(parts[0] ?? '?')
          .slice(0, 2)
          .join('')
  return letters.toUpperCase()
}
