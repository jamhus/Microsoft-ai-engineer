export type ImageAction = 'environment' | 'background';

export interface ImageResult {
  action: ImageAction;
  url: string;
}
