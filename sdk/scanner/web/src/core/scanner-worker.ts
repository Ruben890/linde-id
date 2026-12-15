import { SCANNER_CORE_VERSION } from '../configuration/scanner-version.js';
import init, { analyze, measure_document, rectify, version } from '../../generated/scanner_core.js';
import { CaptureSide, DocumentProfile, QualityCode } from '../contracts/types.js';
import type { CoreRequest, CoreResponse } from './worker-protocol.js';
import { expandDocumentCorners } from './document-margin.js';
import { qualityCode } from './quality-policy.js';

const initialized = init({ module_or_path: new URL('./scanner_core_bg.wasm', import.meta.url) });
self.onmessage = async (event: MessageEvent<CoreRequest>): Promise<void> => {
  const { id, frame, side, profile, policy, preserveBackMargin } = event.data;
  try {
    await initialized;
    if (version() !== SCANNER_CORE_VERSION) {
      throw new Error('CORE_VERSION_MISMATCH');
    }
    const pixels = new Uint8Array(frame.bytes.buffer, frame.bytes.byteOffset, frame.bytes.byteLength);
    const metrics = analyze(pixels, frame.width, frame.height);
    let sharpness = metrics[1] ?? 0;
    let illumination = metrics[2] ?? 0;
    let glare = metrics[3] ?? 1;
    const corners = Array.from(metrics.slice(4));
    let code = qualityCode(sharpness, illumination, glare, corners, side, policy);
    let bytes: Uint8ClampedArray;
    let width = frame.width;
    let height = frame.height;
    if (code === QualityCode.Accepted && side !== CaptureSide.Face) {
      width = Math.max(16, Math.floor(Math.min(2048, documentWidth(corners))));
      height = Math.round(width / (profile === DocumentProfile.Passport ? 1.42 : 1.586));
      bytes = new Uint8ClampedArray(
        rectify(pixels, frame.width, frame.height, new Float64Array(corners), width, height),
      );
      const documentMetrics = measure_document(
        new Uint8Array(bytes.buffer, bytes.byteOffset, bytes.byteLength),
        width,
        height,
      );
      sharpness = documentMetrics[0] ?? 0;
      illumination = documentMetrics[1] ?? 0;
      glare = documentMetrics[2] ?? 1;
      code = qualityCode(sharpness, illumination, glare, corners, side, {
        ...policy,
        minimumSharpness: Math.max(policy.minimumSharpness, policy.minimumDocumentSharpness ?? 80),
      });
      if (
        code === QualityCode.Accepted &&
        preserveBackMargin &&
        side === CaptureSide.Back &&
        profile === DocumentProfile.NationalId
      ) {
        const expanded = expandDocumentCorners(corners, frame.width, frame.height);
        const outputWidth = Math.min(
          2048,
          Math.round(width * (documentWidth(expanded) / documentWidth(corners))),
        );
        const outputHeight = Math.round(outputWidth / 1.586);
        const padded = rectify(
          pixels,
          frame.width,
          frame.height,
          new Float64Array(expanded),
          outputWidth,
          outputHeight,
        );
        bytes.fill(0);
        bytes = new Uint8ClampedArray(padded);
        width = outputWidth;
        height = outputHeight;
      }
    } else {
      bytes = new Uint8ClampedArray(frame.bytes);
    }
    const response: CoreResponse = {
      id,
      value: { frame: { bytes, width, height }, quality: { sharpness, illumination, glare, corners, code } },
    };
    self.postMessage(response, { transfer: [bytes.buffer] });
  } catch {
    self.postMessage({ id, error: true } satisfies CoreResponse);
  } finally {
    frame.bytes.fill(0);
  }
};

function documentWidth(corners: readonly number[]): number {
  const edge = (a: number, b: number): number =>
    Math.hypot((corners[a] ?? 0) - (corners[b] ?? 0), (corners[a + 1] ?? 0) - (corners[b + 1] ?? 0));

  return Math.min(edge(0, 2), edge(6, 4));
}
