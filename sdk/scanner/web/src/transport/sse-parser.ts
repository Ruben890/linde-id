import { createParser } from 'eventsource-parser';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

export interface SseMessage {
  id: string;
  event: string;
  data: string;
}

const maximumCharacters = 65_536;

/** Transport ACL: library framing stays private; callers receive only Scanner contracts. */
export class SseParser {
  private messages: SseMessage[] = [];
  private readonly parser = createParser({
    maxBufferSize: maximumCharacters,
    onEvent: ({ id = '', event = '', data }) => {
      if (id.length + event.length + data.length > maximumCharacters) {
        throw new ScannerError(ScannerErrorCode.InvalidResponse);
      }
      this.messages.push({ id, event, data });
    },
    onError: (error) => {
      // SSE permits unknown fields and invalid retry hints; never expose their values.
      if (error.type === 'max-buffer-size-exceeded') {
        throw new ScannerError(ScannerErrorCode.InvalidResponse);
      }
    },
  });

  push(chunk: string): SseMessage[] {
    try {
      if (chunk.length > maximumCharacters) {
        throw new ScannerError(ScannerErrorCode.InvalidResponse);
      }
      this.parser.feed(chunk);
      return this.messages;
    } catch {
      throw new ScannerError(ScannerErrorCode.InvalidResponse);
    } finally {
      this.messages = [];
    }
  }
}
