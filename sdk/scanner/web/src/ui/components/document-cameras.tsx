import type { JSX } from 'react';
import { ScannerCameraPreset } from '../../camera/scanner-camera-view.js';
import { CaptureSide } from '../../contracts/types.js';
import { ScannerCamera, type ScannerCameraProps } from './scanner-camera.js';

type PresetCameraProps = Omit<ScannerCameraProps, 'preset'>;

/** Opciones comunes de cámara más el lado visual de la cédula. */
export interface DniScannerCameraProps extends PresetCameraProps {
  /** Lado o región que corresponde al paso actual. */
  readonly side?: CaptureSide.Front | CaptureSide.Back;
}

/** Cámara prearmada para el frente o reverso de la cédula. */
export function DniScannerCamera({ side = CaptureSide.Front, ...props }: DniScannerCameraProps): JSX.Element {
  const preset = side === CaptureSide.Back ? ScannerCameraPreset.DniBack : ScannerCameraPreset.DniFront;
  return <ScannerCamera {...props} preset={preset} />;
}

/** Cámara prearmada para la página de datos del pasaporte. */
export function PassportScannerCamera(props: PresetCameraProps): JSX.Element {
  return <ScannerCamera {...props} preset={ScannerCameraPreset.Passport} />;
}
