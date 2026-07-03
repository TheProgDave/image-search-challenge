export interface ImageResult {
  id: string
  thumbnailUrl: string
  smallUrl: string
  authorName: string
  authorProfileUrl: string
  likes: number
}

export type JobState =
  | 'Running'
  | 'Completed'
  | 'PartialSuccess'
  | 'Failed'
  | 'Cancelled'

export interface ImageFailure {
  id: string
  reason: string
}

/** Point-in-time view of a job, returned by `watch(jobId)` and GET /api/jobs/{id}. */
export interface JobSnapshot {
  jobId: string
  query: string
  state: JobState
  total: number | null
  images: ImageResult[]
  failures: ImageFailure[]
  message: string | null
  createdAt: string
  finishedAt: string | null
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
  status: JobState
  message: string
}

// ── HTTP response ─────────────────────────────────────────────────────────────

export interface StartJobResponse {
  jobId: string
}
