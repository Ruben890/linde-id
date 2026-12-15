import type { CaptureSide, DocumentProfile } from '../contracts/types.js';

/** Diseño habilitado por la empresa; los identificadores proceden de su API, no del bundle Web. */
export interface DocumentTag {
  /** Identificador de catálogo o correlación, según el contrato. */
  readonly id: string;
  /** País emisor en código ISO 3166-1 alfa-3. */
  readonly issuingCountryAlpha3: string;
  /** Perfil documental al que se puede aplicar la etiqueta. */
  readonly profile: DocumentProfile;
  /** Lado o región que corresponde al paso actual. */
  readonly side: CaptureSide.Front | CaptureSide.Back;
}
