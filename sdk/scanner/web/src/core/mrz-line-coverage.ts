import type { Frame } from '../contracts/types.js';

const columns = 160;
const rows = 96;

/** Visual coverage for a rectified TD1 back. The server still reads and validates every character. */
export function hasTd1LineCoverage(frame: Frame): boolean {
  const bands = textBands(frame, 0.56, 8);
  if (bands.length !== 3) return false;

  const [first, second, third] = bands;
  if (!first || !second || !third) return false;
  const firstSpacing = second.start - first.start;
  const secondSpacing = third.start - second.start;
  return firstSpacing >= 7 && secondSpacing >= 7 && Math.abs(firstSpacing - secondSpacing) <= 9;
}

function textBands(frame: Frame, bottomStart: number, minimumTransitions: number) {
  if (frame.width < columns || frame.height < rows) return [];

  const bands: { start: number; end: number }[] = [];
  let start = -1;
  for (let row = 0; row < rows; row++) {
    const y = Math.floor(frame.height * (bottomStart + (row / rows) * (1 - bottomStart)));
    if (hasTextAcrossRow(frame, y, minimumTransitions)) {
      if (start === -1) start = row;
    } else if (start !== -1) {
      if (row - start >= 3) bands.push({ start, end: row });
      start = -1;
    }
  }
  return start === -1 ? bands : [];
}

function hasTextAcrossRow(frame: Frame, y: number, minimumTransitions: number): boolean {
  const transitions = [0, 0, 0];
  let previous = 0;
  for (let column = 0; column < columns; column++) {
    const x = Math.floor(frame.width * (0.02 + (column / columns) * 0.96));
    const pixel = (y * frame.width + x) * 4;
    const luminance =
      ((frame.bytes[pixel] ?? 0) * 77 +
        (frame.bytes[pixel + 1] ?? 0) * 150 +
        (frame.bytes[pixel + 2] ?? 0) * 29) >>
      8;
    if (column > 0 && Math.abs(luminance - previous) >= 23) {
      const region = Math.min(2, Math.floor((column * 3) / columns));
      transitions[region] = (transitions[region] ?? 0) + 1;
    }
    previous = luminance;
  }
  return transitions.every((count) => count >= minimumTransitions);
}
