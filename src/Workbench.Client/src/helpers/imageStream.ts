import type { ImageFrame } from '../models/imageStudioTypes';

const INTERRUPTED = 'Bilden avbröts innan den var klar. Försök igen.';

/**
 * Reads a server-sent event stream and calls onFrame for every image as it arrives. The browser's
 * EventSource only supports GET, so the response body of a POST is read here instead.
 */
export const readImageStream = async (
  response: Response,
  onFrame: (frame: ImageFrame) => void,
): Promise<void> => {
  if (!response.body) throw new Error(INTERRUPTED);
  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
  let buffer = '';
  let finished = false;

  while (true) {
    const { done, value } = await reader.read().catch(() => {
      throw new Error(INTERRUPTED);
    });
    if (done) break;

    // An event ends with a blank line; the last piece may be incomplete, so it stays in the buffer.
    const events = (buffer + value).split('\n\n');
    buffer = events.pop() ?? '';
    for (const event of events) {
      const data = event.split('\n').find((line) => line.startsWith('data:'));
      if (!data) continue;
      const frame: ImageFrame = JSON.parse(data.slice('data:'.length));
      finished = frame.preview === null;
      onFrame(frame);
    }
  }

  if (!finished) throw new Error(INTERRUPTED);
};
