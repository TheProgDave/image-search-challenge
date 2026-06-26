import type { SearchResponse } from './types'

// Base URL of the back-end API. Configurable via VITE_API_BASE_URL so the
// port can change without code edits; defaults to the local dev server.
const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5290'

/**
 * Submits a search query to the back end. Returns the parsed response on
 * success, or throws an Error carrying a user-readable message on failure.
 */
export async function search(query: string): Promise<SearchResponse> {
  let response: Response
  try {
    response = await fetch(`${API_BASE_URL}/api/search`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ query }),
    })
  } catch {
    throw new Error('Could not reach the server. Is the back end running?')
  }

  // The back end uses a { success, message } envelope, including for errors.
  const data = (await response.json().catch(() => null)) as SearchResponse | null

  if (!response.ok || !data) {
    throw new Error(data?.message ?? `Request failed (${response.status}).`)
  }

  // Image URLs are served by the back end relative to its origin; resolve them
  // to absolute URLs the browser can load directly.
  return {
    ...data,
    images: data.images.map((image) => ({
      ...image,
      thumbnailUrl: resolveUrl(image.thumbnailUrl),
      smallUrl: resolveUrl(image.smallUrl),
    })),
  }
}

// Resolves a back-end-relative path (e.g. "/images/...") against the API base
// URL; leaves absolute URLs untouched.
function resolveUrl(url: string): string {
  return url.startsWith('/') ? `${API_BASE_URL}${url}` : url
}
