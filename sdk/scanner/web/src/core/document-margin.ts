const marginOnEachEdge = 0.03;

export function expandDocumentCorners(corners: readonly number[], width: number, height: number): number[] {
  const center = [
    ((corners[0] ?? 0) + (corners[2] ?? 0) + (corners[4] ?? 0) + (corners[6] ?? 0)) / 4,
    ((corners[1] ?? 0) + (corners[3] ?? 0) + (corners[5] ?? 0) + (corners[7] ?? 0)) / 4,
  ];
  const deltas = corners.map((value, index) => (value - (center[index % 2] ?? 0)) * 2 * marginOnEachEdge);
  let fraction = 1;
  for (const [index, delta] of deltas.entries()) {
    if (delta === 0) continue;
    const limit = index % 2 === 0 ? width - 1 : height - 1;
    const value = corners[index] ?? 0;
    fraction = Math.min(fraction, delta > 0 ? (limit - value) / delta : -value / delta);
  }

  return corners.map((value, index) => value + (deltas[index] ?? 0) * Math.max(0, fraction));
}
