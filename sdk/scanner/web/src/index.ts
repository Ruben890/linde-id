export { LindeIdScanner } from './scanner/linde-id-scanner.js';
export { HttpDocumentCaptureValidator } from './classification/http-document-capture-validator.js';
export type { DocumentTag } from './classification/document-tag.js';
export type { HttpDocumentCaptureOptions } from './classification/http-document-capture-options.js';
export type { DocumentCaptureValidator } from './classification/document-capture-validator.js';
export { ScannerBuilder } from './scanner/scanner-builder.js';
export { BrowserCamera } from './camera/browser-camera.js';
export type { BrowserCameraOptions } from './camera/camera-options.js';
export { WasmCore } from './core/wasm-core.js';
export { renderPairing, redeemPairing } from './scanner/pairing.js';
export * from './contracts/types.js';
export { ScannerError, ScannerErrorCode } from './contracts/errors.js';
export type { CameraAdapter } from './camera/camera-adapter.js';
export type { CoreAdapter } from './core/core-adapter.js';

export { BrowserDeviceDetector, DeviceKind, classifyDevice } from './device/device-detector.js';
export type { DeviceDetector, DeviceSignals } from './device/device-detector.js';

export { defaultScannerTexts } from './configuration/scanner-texts.js';
export type { ScannerTexts } from './configuration/scanner-texts.js';

export { SCANNER_WEB_VERSION, SCANNER_CORE_VERSION } from './configuration/scanner-version.js';

export type { AppReturnOptions, ResolvedAppReturnOptions } from './navigation/app-return-options.js';

export { ValidationStage } from './contracts/validation-stage.js';
export type { ValidationNotice } from './contracts/validation-stage.js';

export { DocumentFailureReason } from './contracts/document-failure-reason.js';

export type {
  ScannerLocalizationAdapter,
  ScannerLocalizationOptions,
  ScannerLocalizationRequest,
  ScannerMessages,
  ScannerMessageKey,
} from './localization/contracts/scanner-localization.js';
export { I18nextLocalizationAdapter } from './localization/adapters/i18next-localization-adapter.js';
export { ScannerIcon, ScannerUiLayout } from './configuration/scanner-ui-options.js';
export type { ScannerUiOptions, ScannerIcons } from './configuration/scanner-ui-options.js';

export type { ScannerDocumentTypes } from './configuration/document-types.js';

export { createLindeIdSDK, LindeIdSdk } from './onboarding/linde-id-sdk.js';
export { LindeIdMode, LindeIdStep } from './onboarding/contracts.js';
export type {
  DniInput,
  PassportInput,
  LindeIdEvents,
  LindeIdResult,
  LindeIdRouting,
  LindeIdSdkOptions,
  SessionResult,
} from './onboarding/contracts.js';

export { CaptureFeedbackTone, CaptureMode } from './capture/capture-feedback.js';
export type { ScannerCaptureFeedback } from './capture/capture-feedback.js';
export { ScannerCameraPreset, createScannerCamera } from './camera/scanner-camera-view.js';
export type {
  ScannerCameraColors,
  ScannerCameraView,
  ScannerCameraViewOptions,
} from './camera/scanner-camera-view.js';

export { ScannerBackendErrorCode } from './contracts/backend-error-code.js';
export {
  resolveScannerProblem,
  type ScannerProblem,
  type ScannerProblemCode,
} from './localization/scanner-problem.js';
