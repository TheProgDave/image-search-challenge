import type { ImageResult } from '../types'

interface ImageCardProps {
  image: ImageResult
}

export function ImageCard({ image }: ImageCardProps) {
  return (
    <figure className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm dark:border-gray-700 dark:bg-gray-800">
      <a href={image.smallUrl} target="_blank" rel="noreferrer">
        <img
          src={image.thumbnailUrl}
          alt={`Photo by ${image.authorName}`}
          loading="lazy"
          className="aspect-square w-full object-cover"
        />
      </a>
      <figcaption className="flex items-center justify-between px-3 py-2 text-sm">
        <a
          href={image.authorProfileUrl}
          target="_blank"
          rel="noreferrer"
          className="truncate text-gray-700 hover:text-violet-600 hover:underline dark:text-gray-300"
        >
          {image.authorName}
        </a>
        <span className="shrink-0 text-gray-500 dark:text-gray-400">
          ♥ {image.likes}
        </span>
      </figcaption>
    </figure>
  )
}
