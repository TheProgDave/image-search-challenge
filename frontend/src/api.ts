import type { ImageResult, StartJobResponse } from './types'

export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5290'

/**
 * Submits a search query to the back end. Returns the job ID immediately;
 * call `watch(jobId)` on the hub to receive the snapshot and live events.
 */
export async function startSearch(query: string): Promise<StartJobResponse> {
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

  const data = (await response.json().catch(() => null)) as StartJobResponse | null

  if (!response.ok || !data) {
    const msg = (data as { message?: string } | null)?.message
    throw new Error(msg ?? `Request failed (${response.status}).`)
  }

  return data
}

/** Resolves a back-end-relative image path against the API origin. */
export function resolveImageUrls(image: ImageResult): ImageResult {
  return {
    ...image,
    thumbnailUrl: resolveUrl(image.thumbnailUrl),
    smallUrl: resolveUrl(image.smallUrl),
  }
}

function resolveUrl(url: string): string {
  return url.startsWith('/') ? `${API_BASE_URL}${url}` : url
}
