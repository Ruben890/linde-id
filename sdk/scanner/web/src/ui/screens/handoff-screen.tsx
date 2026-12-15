import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow, Hint } from '../components/screen-layout.js';
import { primary, subtle, heading, paragraph } from '../styles/view-classes.js';
import { usePairingCanvas } from '../hooks/use-pairing-canvas.js';

export function HandoffScreen({ model }: ScannerScreenProps): JSX.Element {
  const { canvas, pairing, generating } = usePairingCanvas(model);
  return (
    <>
      <Panel>
        <Eyebrow>{model.texts.handoffStep}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.texts.handoffTitle}
        </h2>
        <p className={paragraph}>{model.texts.handoffDescription}</p>
        <slot name="scanner-icon-qr" />
        <canvas
          ref={canvas}
          className="mx-auto my-5 block w-[232px] max-w-full"
          aria-label={model.texts.qrLabel}
        />
        <Hint>{model.texts.qrHint}</Hint>
        <p className="mt-3 text-xs" role="status">
          {model.qrExpires
            ? `${model.texts.qrValidUntil} ${model.qrExpires.toLocaleTimeString(model.texts.language)}`
            : model.texts.qrEmpty}
        </p>
      </Panel>
      <Footer>
        <ScannerButton className={primary} onClick={pairing} disabled={model.busy || generating}>
          {model.texts.generateQr}
        </ScannerButton>
        <ScannerButton className={subtle} onClick={model.cancel}>
          {model.texts.cancel}
        </ScannerButton>
      </Footer>
    </>
  );
}
