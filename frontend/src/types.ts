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

export interface SearchResponse {
  success: boolean
  message: string
  status: JobStatus
  images: ImageResult[]
  failures: ImageFailure[]
}
