import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type { Frame } from '../contracts/types.js';
import { passportPhotoAccept } from '../configuration/passport-photo.js';

const supportedTypes = passportPhotoAccept.split(',');
const jpegSignature = [0xff, 0xd8, 0xff];
const pngSignature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
const maximumPhotoPixels = 48_000_000;
const maximumFrameEdge = 2560;
const maximumFramePixels = 2560 * 1920;

export async function decodePassportPhoto(
  photo: File,
  maximumPhotoBytes: number,
  signal: AbortSignal,
): Promise<Frame> {
  signal.throwIfAborted();
  if (!supportedTypes.includes(photo.type) || photo.size === 0 || photo.size > maximumPhotoBytes) {
    throw new ScannerError(ScannerErrorCode.InvalidPassportPhoto, true);
  }

  let bitmap: ImageBitmap;
  try {
    const signature = photo.type === 'image/jpeg' ? jpegSignature : pngSignature;
    const header = new Uint8Array(await photo.slice(0, signature.length).arrayBuffer());
    signal.throwIfAborted();
    if (!signature.every((byte, index) => header[index] === byte)) {
      throw new ScannerError(ScannerErrorCode.InvalidPassportPhoto, true);
    }
    bitmap = await createImageBitmap(photo);
  } catch {
    signal.throwIfAborted();
    throw new ScannerError(ScannerErrorCode.InvalidPassportPhoto, true);
  }

  const canvas = document.createElement('canvas');
  try {
    signal.throwIfAborted();
    const pixels = bitmap.width * bitmap.height;
    if (pixels > maximumPhotoPixels) {
      throw new ScannerError(ScannerErrorCode.InvalidPassportPhoto, true);
    }
    const scale = Math.min(
      1,
      maximumFrameEdge / Math.max(bitmap.width, bitmap.height),
      Math.sqrt(maximumFramePixels / pixels),
    );
    canvas.width = Math.floor(bitmap.width * scale);
    canvas.height = Math.floor(bitmap.height * scale);
    if (canvas.width < 16 || canvas.height < 16) {
      throw new ScannerError(ScannerErrorCode.InvalidPassportPhoto, true);
    }
    const context = canvas.getContext('2d', { willReadFrequently: true });
    if (!context) throw new ScannerError(ScannerErrorCode.Core, true);

    context.fillStyle = '#ffffff';
    context.fillRect(0, 0, canvas.width, canvas.height);
    context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    return {
      bytes: context.getImageData(0, 0, canvas.width, canvas.height).data,
      width: canvas.width,
      height: canvas.height,
    };
  } finally {
    bitmap.close();
    canvas.width = 0;
    canvas.height = 0;
  }
}
