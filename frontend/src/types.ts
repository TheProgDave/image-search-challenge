export interface ImageResult {
  id: string
  thumbnailUrl: string
  smallUrl: string
  authorName: string
  authorProfileUrl: string
  likes: number
}

export type JobStatus = 'Completed' | 'PartialSuccess' | 'Failed'

export interface ImageFailure {
  id: string
  reason: string
}

// ── SignalR event payloads ────────────────────────────────────────────────────

export interface JobStartedEvent {
  jobId: string
  total: number
}

export interface ImageProgressEvent {
  jobId: string
  type: 'success' | 'failure'
  result?: ImageResult
  failure?: ImageFailure
}

export interface JobCompleteEvent {
  jobId: string
  status: JobStatus
  message: string
}

// ── HTTP response ─────────────────────────────────────────────────────────────

export interface StartJobResponse {
  jobId: string
}
