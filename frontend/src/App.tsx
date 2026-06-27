import { useState } from 'react'
import { search } from './api'
import type { ImageResult } from './types'
import { SearchBar } from './components/SearchBar'
import { ResultsGrid } from './components/ResultsGrid'

function App() {
  const [images, setImages] = useState<ImageResult[]>([])
  const [status, setStatus] = useState<string | null>(null)
  const [failedCount, setFailedCount] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [searched, setSearched] = useState(false)

  async function handleSearch(query: string) {
    setLoading(true)
    setError(null)
    setStatus(null)
    setFailedCount(0)
    setSearched(true)
    try {
      const response = await search(query)
      setImages(response.images)
      setStatus(response.message)
      setFailedCount(response.failures?.length ?? 0)
    } catch (err) {
      setImages([])
      setError(err instanceof Error ? err.message : 'Something went wrong.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="mx-auto max-w-6xl px-4 py-8">
      <header className="mb-6 text-center">
        <h1 className="text-3xl font-semibold text-gray-900 dark:text-gray-100">
          Image Search
        </h1>
        <p className="mt-1 text-gray-500 dark:text-gray-400">
          Search images powered by Unsplash.
        </p>
      </header>

      <div className="mx-auto mb-6 max-w-xl">
        <SearchBar onSearch={handleSearch} disabled={loading} />
      </div>

      {error && (
        <div
          role="alert"
          className="mx-auto mb-6 max-w-xl rounded-lg border border-red-300 bg-red-50 px-4 py-3 text-red-700 dark:border-red-800 dark:bg-red-950 dark:text-red-300"
        >
          {error}
        </div>
      )}

      {loading && (
        <p className="text-center text-gray-500 dark:text-gray-400">
          Searching…
        </p>
      )}

      {!loading && failedCount > 0 && (
        <div
          role="status"
          className="mx-auto mb-6 max-w-xl rounded-lg border border-amber-300 bg-amber-50 px-4 py-3 text-amber-800 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-300"
        >
          {failedCount} image{failedCount === 1 ? '' : 's'} couldn’t be loaded and{' '}
          {failedCount === 1 ? 'was' : 'were'} skipped.
        </div>
      )}

      {!loading && status && (
        <p className="mb-4 text-center text-sm text-gray-500 dark:text-gray-400">
          {status}
        </p>
      )}

      {!loading && images.length > 0 && <ResultsGrid images={images} />}

      {!loading && !error && searched && images.length === 0 && (
        <p className="text-center text-gray-500 dark:text-gray-400">
          No images found.
        </p>
      )}
    </div>
  )
}

export default App
