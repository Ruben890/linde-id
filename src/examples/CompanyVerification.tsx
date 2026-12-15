import { useId, useRef, type ChangeEvent } from 'react';
import { CaptureSide, ScannerCameraPreset, ScannerState, SessionStatus } from '@linde-id/scanner-web';
import {
  ScannerButton,
  ScannerCamera,
  ScannerPassportPhotoButton,
  ScannerPhotoPreview,
  ScannerValidationStatus,
} from '@linde-id/scanner-web/ui';
import { ScannerLivenessPanel, ScannerLivenessProgressState } from '@linde-id/scanner-web/liveness';
import '@linde-id/scanner-web/liveness.css';
import { useCompanyVerification, type CompanyVerificationOptions } from './use-company-verification';

type Flow = ReturnType<typeof useCompanyVerification>;

function PassportPhotoActions({ busy, choosePhoto }: Pick<Flow, 'busy' | 'choosePhoto'>) {
  const id = useId();
  const helpId = `${id}-help`;
  const cameraId = `${id}-camera`;
  const fileId = `${id}-file`;

  // Ambas entradas entregan un File al SDK. El atributo accept solo orienta al selector.
  function selectPhoto(event: ChangeEvent<HTMLInputElement>) {
    const file = event.currentTarget.files?.[0];
    event.currentTarget.value = '';
    if (file) void choosePhoto(file);
  }

  return (
    <fieldset disabled={busy} aria-describedby={helpId}>
      <legend>Página de datos del pasaporte</legend>
      <p id={helpId}>Incluye toda la página y las dos líneas inferiores. Usa JPG o PNG.</p>
      <ScannerPassportPhotoButton htmlFor={cameraId} className="passport-action">
        Tomar foto
      </ScannerPassportPhotoButton>
      <input
        id={cameraId}
        type="file"
        accept="image/jpeg,image/png"
        capture="environment"
        onChange={selectPhoto}
      />
      <ScannerPassportPhotoButton htmlFor={fileId} className="passport-action">
        Subir archivo
      </ScannerPassportPhotoButton>
      <input id={fileId} type="file" accept="image/jpeg,image/png" onChange={selectPhoto} />
    </fieldset>
  );
}

function VerificationPanel({ flow, options }: { flow: Flow; options: CompanyVerificationOptions }) {
  const pairing = useRef<HTMLCanvasElement>(null);
  const { capture, result, busy } = flow;

  if (result) {
    return (
      <section>
        <h2>Identidad verificada</h2>
        <ScannerButton onClick={() => options.onComplete(result)}>Continuar con el alta</ScannerButton>
      </section>
    );
  }
  if (flow.expired || capture?.state === ScannerState.Closed) {
    return (
      <section>
        <h2>{flow.expired ? 'Tu sesión caducó' : 'La verificación terminó'}</h2>
        <ScannerButton onClick={options.onRestart}>Volver al alta</ScannerButton>
      </section>
    );
  }
  if (!capture) {
    return (
      <form
        onSubmit={(event) => {
          event.preventDefault();
          void flow.begin(new FormData(event.currentTarget));
        }}
      >
        <h2>Elige tu documento</h2>
        <label>
          Tipo{' '}
          <select name="document">
            <option value="card">Cédula</option>
            <option value="passport">Pasaporte</option>
          </select>
        </label>
        <label>
          Número <input name="number" required />
        </label>
        <label>
          País emisor <input name="country" defaultValue="DO" maxLength={2} required />
        </label>
        <ScannerButton type="submit" disabled={busy}>
          {busy ? 'Preparando…' : 'Continuar'}
        </ScannerButton>
      </form>
    );
  }
  if (capture.state === ScannerState.Handoff) {
    return (
      <section>
        <h2>Continúa en tu móvil</h2>
        {options.configurePairing ? (
          <>
            <canvas ref={pairing} aria-label="Código QR para continuar en el móvil" />
            <ScannerButton
              disabled={busy}
              onClick={() => {
                if (pairing.current) void flow.pair(pairing.current);
              }}
            >
              Mostrar código QR
            </ScannerButton>
          </>
        ) : (
          <p>Abre el alta en tu móvil para continuar.</p>
        )}
      </section>
    );
  }
  if (capture.status === SessionStatus.DocumentRetryRequired) {
    return (
      <section>
        <h2>Repite la captura del documento</h2>
        <ScannerButton disabled={busy} onClick={flow.retryDocument}>
          Volver a capturar
        </ScannerButton>
      </section>
    );
  }
  if (capture.state === ScannerState.Error) {
    return (
      <section>
        <h2>Este paso necesita otro intento</h2>
        <ScannerButton disabled={busy} onClick={flow.retry}>
          Reintentar
        </ScannerButton>
      </section>
    );
  }
  // El panel facial presenta la cámara del proveedor y conserva la espera tras cerrar el reto.
  if (flow.waitingForFaceResult || capture.status === SessionStatus.FaceProcessing) {
    return (
      <ScannerLivenessPanel
        title="Comprobando tu rostro"
        cameraHelp="Mira de frente y mantén el móvil estable."
        progress={{
          state: ScannerLivenessProgressState.Checking,
          label: 'Comprobación facial',
          message: 'Espera la confirmación antes de continuar.',
        }}
      />
    );
  }
  if (flow.isFace && flow.canTakePicture) {
    return (
      <ScannerLivenessPanel
        title="Prueba de vida"
        cameraHelp="Mira de frente y mantén el móvil estable."
        camera={flow.faceChallengeActive ? options.faceCamera : undefined}
        status={flow.faceChallengeActive ? 'Reto facial en curso.' : 'Busca un lugar bien iluminado.'}
        {...(flow.faceChallengeActive
          ? { cancel: { label: 'Cancelar prueba', onClick: flow.cancelFace } }
          : { action: { label: 'Iniciar prueba de vida', onClick: flow.verifyFace, disabled: busy } })}
      />
    );
  }

  // Confirma o repite la imagen temporal que produjo el scanner.
  if (capture.state === ScannerState.Preview && capture.preview) {
    return (
      <section>
        <h2>Revisa la imagen</h2>
        <ScannerPhotoPreview src={capture.preview} alt="Foto del documento pendiente de confirmación" />
        <ScannerButton disabled={busy} onClick={flow.retake}>
          Repetir
        </ScannerButton>
        <ScannerButton disabled={busy} onClick={flow.confirm}>
          Usar esta foto
        </ScannerButton>
      </section>
    );
  }
  if (flow.canTakePicture && !flow.waitingForFaceResult) {
    return (
      <section>
        <h2>
          {capture.passport
            ? 'Fotografía la página de datos'
            : capture.side === CaptureSide.Back
              ? 'Fotografía el reverso'
              : 'Fotografía el frente'}
        </h2>
        <p>Mantén visibles las cuatro esquinas y evita los reflejos.</p>
        {/* El pasaporte usa la foto del archivo y pasa por las mismas validaciones del SDK. */}
        {capture.passport ? (
          <PassportPhotoActions busy={busy} choosePhoto={flow.choosePhoto} />
        ) : (
          <ScannerButton disabled={busy} onClick={flow.takePicture}>
            Capturar foto
          </ScannerButton>
        )}
      </section>
    );
  }
  return (
    <section>
      <h2>Comprobando tu verificación</h2>
      <ScannerValidationStatus
        className="scanner-liveness__progress"
        label="Validación documental"
        message="Espera el resultado antes de continuar."
      />
    </section>
  );
}

export function CompanyVerification(options: CompanyVerificationOptions) {
  const flow = useCompanyVerification(options);
  const showVideo = flow.canTakePicture && !flow.isFace && !flow.capture?.passport;
  const preset =
    flow.capture?.side === CaptureSide.Back ? ScannerCameraPreset.DniBack : ScannerCameraPreset.DniFront;
  return (
    <main>
      <h1>Verifica tu identidad</h1>
      {/* Mantén montada la cámara. Así el Builder conserva la misma referencia de vídeo al cambiar de pantalla. */}
      <div hidden={!showVideo}>
        <ScannerCamera scanner={flow.scanner} videoRef={flow.video} preset={preset} showOutline />
      </div>
      <VerificationPanel flow={flow} options={options} />
      {flow.notice && <p role="status">{flow.notice}</p>}
    </main>
  );
}
