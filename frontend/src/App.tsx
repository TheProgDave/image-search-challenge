import { useEffect, useRef, useState } from 'react'
import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr'
import { API_BASE_URL, resolveImageUrls, startSearch } from './api'
import type {
  ImageProgressEvent,
  ImageResult,
  JobCompleteEvent,
  JobStartedEvent,
} from './types'
import { SearchBar } from './components/SearchBar'
import { ResultsGrid } from './components/ResultsGrid'

function App() {
  const connRef = useRef<HubConnection | null>(null)
  const [connectionId, setConnectionId] = useState<string | null>(null)

  const [images, setImages] = useState<ImageResult[]>([])
  const [processed, setProcessed] = useState(0)
  const [total, setTotal] = useState<number | null>(null)
  const [failedCount, setFailedCount] = useState(0)
  const [status, setStatus] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [searched, setSearched] = useState(false)

  useEffect(() => {
    const conn = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/progress`, { withCredentials: true })
      .withAutomaticReconnect()
      .build()

    conn.on('jobStarted', (data: JobStartedEvent) => {
      setTotal(data.total)
    })

    conn.on('imageProgress', (data: ImageProgressEvent) => {
      if (data.type === 'success' && data.result) {
        setImages((prev) => [...prev, resolveImageUrls(data.result!)])
      } else {
        setFailedCount((prev) => prev + 1)
      }
      setProcessed((prev) => prev + 1)
    })

    conn.on('jobComplete', (data: JobCompleteEvent) => {
      setStatus(data.message)
      setLoading(false)
    })

    // Guard against React Strict Mode's double-invoke: if cleanup fires before
    // start() resolves, ignore the rejected promise rather than showing an error
    // the second connection will fix on its own.
    let active = true
    conn
      .start()
      .then(() => { if (active) setConnectionId(conn.connectionId) })
      .catch(() => { if (active) setError('Could not connect to the server.') })

    connRef.current = conn
    return () => {
      active = false
      conn.stop()
    }
  }, [])

  async function handleSearch(query: string) {
    if (!connectionId) return

    setLoading(true)
    setError(null)
    setStatus(null)
    setImages([])
    setProcessed(0)
    setTotal(null)
    setFailedCount(0)
    setSearched(true)

    try {
      await startSearch(query, connectionId)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong.')
      setLoading(false)
    }
  }

  const progressLabel =
    total !== null
      ? `Processing: ${processed} of ${total}…`
      : 'Searching…'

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
        <SearchBar onSearch={handleSearch} disabled={loading || !connectionId} />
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
          {progressLabel}
        </p>
      )}

      {!loading && failedCount > 0 && (
        <div
          role="status"
          className="mx-auto mb-6 max-w-xl rounded-lg border border-amber-300 bg-amber-50 px-4 py-3 text-amber-800 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-300"
        >
          {failedCount} image{failedCount === 1 ? '' : 's'} couldn't be loaded and{' '}
          {failedCount === 1 ? 'was' : 'were'} skipped.
        </div>
      )}

      {!loading && status && (
        <p className="mb-4 text-center text-sm text-gray-500 dark:text-gray-400">
          {status}
        </p>
      )}

      {images.length > 0 && <ResultsGrid images={images} />}

      {!loading && !error && !status && searched && images.length === 0 && (
        <p className="text-center text-gray-500 dark:text-gray-400">
          No images found.
        </p>
      )}
    </div>
  )
}

export default App
