export interface ImageResult {
  id: string
  thumbnailUrl: string
  smallUrl: string
  authorName: string
  authorProfileUrl: string
  likes: number
}

export interface SearchResponse {
  success: boolean
  message: string
  images: ImageResult[]
}
