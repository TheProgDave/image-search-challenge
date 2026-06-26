import type { ImageResult } from '../types'
import { ImageCard } from './ImageCard'

interface ResultsGridProps {
  images: ImageResult[]
}

export function ResultsGrid({ images }: ResultsGridProps) {
  return (
    <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5">
      {images.map((image) => (
        <ImageCard key={image.id} image={image} />
      ))}
    </div>
  )
}
