import type {
  DocumentProfile,
  Frame,
  ProcessedFrame,
  QualityPolicy,
  CaptureSide,
} from '../contracts/types.js';
/** ACL del motor visual. No realiza consultas a autoridades ni acredita autenticidad. */
export interface CoreAdapter {
  /** Analiza RGBA, lado, perfil y política; devuelve geometría, calidad y píxeles rectificados.
   * @param signal Cancela el análisis y permite liberar los buffers.
   * @param preserveBackMargin Conserva píxeles del encuadre alrededor del reverso de una cédula.
   */
  process(
    frame: Frame,
    side: CaptureSide,
    profile: DocumentProfile,
    policy: QualityPolicy,
    signal: AbortSignal,
    preserveBackMargin?: boolean,
  ): Promise<ProcessedFrame>;
  /** Termina tareas y libera los recursos del motor. */
  dispose(): void;
}
