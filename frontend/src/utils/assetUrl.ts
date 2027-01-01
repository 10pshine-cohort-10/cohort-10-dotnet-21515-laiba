/**
 * Turns a path the API returns (such as an avatar's `/api/avatars/...`) into a URL the browser can load:
 * the API may run on another origin than the app.
 */
export function apiAssetUrl(path: string | null | undefined): string | undefined {
  if (!path) {
    return undefined
  }
  return `${import.meta.env.VITE_API_BASE_URL ?? ''}${path}`
}
