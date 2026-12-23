/** One image in the stream from the API (base64 PNG). */
export interface ImageFrame {
  image: string;
  /** 1, 2, 3 while the image is still being made; null when it is finished. */
  preview: number | null;
}
