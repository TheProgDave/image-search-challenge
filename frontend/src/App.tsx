import { useEffect, useRef, useState } from 'react'
import { HubConnectionBuilder } from '@microsoft/signalr'
import type { HubConnection } from '@microsoft/signalr'
import { API_BASE_URL, resolveImageUrls, startSearch } from './api'
import type {
  ImageProgressEvent,
  ImageResult,
  JobCompleteEvent,
  JobSnapshot,
  JobStartedEvent,
} from './types'
import { SearchBar } from './components/SearchBar'
import { ResultsGrid } from './components/ResultsGrid'

const ACTIVE_JOB_KEY = 'activeJobId'

function App() {
  const connRef = useRef<HubConnection | null>(null)
  const activeJobRef = useRef<string | null>(sessionStorage.getItem(ACTIVE_JOB_KEY))
  const [connected, setConnected] = useState(false)

  const [images, setImages] = useState<ImageResult[]>([])
  const [failedIds, setFailedIds] = useState<string[]>([])
  const [total, setTotal] = useState<number | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  // Watch guarantees no gap but possible overlap between the snapshot and
  // subsequent live events, so every apply is idempotent by image id.
  function applySnapshot(snap: JobSnapshot) {
    setTotal((prev) => snap.total ?? prev)
    setImages((prev) => [
      ...prev,
      ...snap.images.filter((img) => !prev.some((p) => p.id === img.id)).map(resolveImageUrls),
    ])
    setFailedIds((prev) => [
      ...prev,
      ...snap.failures.map((f) => f.id).filter((id) => !prev.includes(id)),
    ])
    if (snap.state === 'Running') {
      setLoading(true)
    } else {
      setStatus(snap.message)
      setLoading(false)
    }
  }

  useEffect(() => {
    const conn = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/progress`, { withCredentials: true })
      .withAutomaticReconnect()
      .build()

    async function watchActiveJob() {
      const jobId = activeJobRef.current
      if (!jobId) return
      const snap = await conn.invoke<JobSnapshot | null>('watch', jobId)
      if (snap) {
        applySnapshot(snap)
      } else {
        // Unknown or evicted per the retention window — nothing to restore.
        activeJobRef.current = null
        sessionStorage.removeItem(ACTIVE_JOB_KEY)
      }
    }

    conn.on('jobStarted', (data: JobStartedEvent) => {
      if (data.jobId !== activeJobRef.current) return
      setTotal(data.total)
    })

    conn.on('imageProgress', (data: ImageProgressEvent) => {
      if (data.jobId !== activeJobRef.current) return
      if (data.type === 'success' && data.result) {
        const result = data.result
        setImages((prev) =>
          prev.some((img) => img.id === result.id) ? prev : [...prev, resolveImageUrls(result)],
        )
      } else if (data.failure) {
        const failure = data.failure
        setFailedIds((prev) => (prev.includes(failure.id) ? prev : [...prev, failure.id]))
      }
    })

    conn.on('jobComplete', (data: JobCompleteEvent) => {
      if (data.jobId !== activeJobRef.current) return
      setStatus(data.message)
      setLoading(false)
    })

    // Group membership dies with the connection id, so rejoin after every
    // reconnect and let the snapshot fill whatever was missed offline.
    conn.onreconnected(() => {
      watchActiveJob().catch(() => {})
    })

    // React Strict Mode double-invokes effects: active=false suppresses state
    // updates from a start() that was still pending when cleanup fired.
    let active = true
    conn
      .start()
      .then(() => {
        if (!active) return
        setConnected(true)
        return watchActiveJob()
      })
      .catch(() => {
        if (active) setError('Could not connect to the server.')
      })

    connRef.current = conn
    return () => {
      active = false
      setConnected(false)
      connRef.current = null
      conn.stop()
    }
  }, [])

  async function handleSearch(query: string) {
    const conn = connRef.current
    if (!conn) return

    setLoading(true)
    setError(null)
    setStatus(null)
    setImages([])
    setFailedIds([])
    setTotal(null)

    try {
      const { jobId } = await startSearch(query)
      activeJobRef.current = jobId
      sessionStorage.setItem(ACTIVE_JOB_KEY, jobId)
      const snap = await conn.invoke<JobSnapshot | null>('watch', jobId)
      if (snap) applySnapshot(snap)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong.')
      setLoading(false)
    }
  }

  const processed = images.length + failedIds.length
  const failedCount = failedIds.length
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
        <SearchBar onSearch={handleSearch} disabled={loading || !connected} />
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
    </div>
  )
}

export default App
