/**
 * Reads a server-sent event stream and calls onEvent for every event as it arrives. The browser's
 * EventSource only supports GET, so the response body of a POST is read here instead.
 */
export const readEventStream = async <T>(
  response: Response,
  onEvent: (event: T) => void,
  interruptedMessage: string,
): Promise<void> => {
  if (!response.body) throw new Error(interruptedMessage);
  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
  let buffer = '';

  while (true) {
    const { done, value } = await reader.read().catch(() => {
      throw new Error(interruptedMessage);
    });
    if (done) break;

    // An event ends with a blank line; the last piece may be incomplete, so it stays in the buffer.
    const events = (buffer + value).split('\n\n');
    buffer = events.pop() ?? '';
    for (const event of events) {
      const data = event.split('\n').find((line) => line.startsWith('data:'));
      if (data) onEvent(JSON.parse(data.slice('data:'.length)) as T);
    }
  }
};
