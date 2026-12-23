import type { ImageFrame } from '../models/imageStudioTypes';
import { readEventStream } from './eventStream';

const INTERRUPTED = 'Bilden avbröts innan den var klar. Försök igen.';

/** Calls onFrame for every image as it arrives, and fails if the finished image never comes. */
export const readImageStream = async (
  response: Response,
  onFrame: (frame: ImageFrame) => void,
): Promise<void> => {
  let finished = false;
  await readEventStream<ImageFrame>(
    response,
    (frame) => {
      finished = frame.preview === null;
      onFrame(frame);
    },
    INTERRUPTED,
  );
  if (!finished) throw new Error(INTERRUPTED);
};
