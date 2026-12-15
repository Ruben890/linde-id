import type { DocumentFailureReason } from './document-failure-reason.js';
import type { CaptureSide } from './types.js';

/** Etapas de recepción y comparación documental notificadas por el servidor. */
export enum ValidationStage {
  /** La plataforma recibió la captura. */
  Received = 'verification.document_received',
  /** La comparación empresarial sigue pendiente. */
  CompanyPending = 'verification.company_pending',
  /** La fuente empresarial confirmó los datos documentales. */
  CompanyMatched = 'verification.company_matched',
  /** La comparación empresarial rechazó el documento. */
  CompanyRejected = 'verification.company_rejected',
  /** La fuente no pudo confirmar el resultado en ese momento. */
  CompanyUnavailable = 'verification.company_unavailable',
  /** La comparación facial no confirmó la coincidencia con el retrato. */
  FaceRejected = 'verification.face_rejected',
}

/** Aviso de progreso documental sin los datos del titular. */
export interface ValidationNotice {
  /** Código operativo opcional que explica el resultado. */
  reason?: DocumentFailureReason | null;
  /** Etapa actual de la vista o de la validación. */
  stage: ValidationStage;
  /** Identificador opaco de la captura. */
  captureId: string | null;
  /** Lado o región que corresponde al paso actual. */
  side: CaptureSide | null;
}

export function validationStage(eventType: string): ValidationStage | undefined {
  return Object.values(ValidationStage).find((stage) => stage === eventType);
}
