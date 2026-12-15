/** Convierte cuatro esquinas normalizadas en cuatro trazos SVG que siguen sus aristas. */
export function documentOutline(corners: readonly number[]): string | undefined {
  if (corners.length !== 8 || !corners.every((value) => Number.isFinite(value) && value > 0 && value < 1)) {
    return undefined;
  }
  const paths: string[] = [];
  for (let index = 0; index < 8; index += 2) {
    const x = corners[index]! * 100;
    const y = corners[index + 1]! * 100;
    const previous = (index + 6) % 8;
    const next = (index + 2) % 8;
    const beforeX = x + (corners[previous]! * 100 - x) * 0.18;
    const beforeY = y + (corners[previous + 1]! * 100 - y) * 0.18;
    const afterX = x + (corners[next]! * 100 - x) * 0.18;
    const afterY = y + (corners[next + 1]! * 100 - y) * 0.18;
    paths.push(`M${beforeX} ${beforeY}L${x} ${y}L${afterX} ${afterY}`);
  }
  return paths.join('');
}

export const documentFrameCorners = 'M12 29V16H25M75 16H88V29M88 71V84H75M25 84H12V71';
export const faceFrameOval = { cx: 160, cy: 111, rx: 66, ry: 85 } as const;
