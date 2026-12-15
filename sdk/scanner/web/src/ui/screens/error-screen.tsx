import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import { ScannerIcon } from '../../configuration/scanner-ui-options.js';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Art } from '../components/capture-art.js';
import { ScannerErrorDetails } from '../components/scanner-error-details.js';
import { Footer, Panel } from '../components/screen-layout.js';
import { heading, paragraph, primary, subtle } from '../styles/view-classes.js';

/** Pantalla incluida para fallos de verificación, con explicación y reintento. */
export function ErrorScreen({ model, scanner, requestNewSession }: ScannerScreenProps): JSX.Element {
  const title = model.isDocumentInvalid
    ? model.texts.validationInvalidDocument
    : model.texts.verificationErrorTitle;
  return (
    <>
      <Panel>
        <h2 tabIndex={-1} className={heading}>
          {title}
        </h2>
        {scanner?.ui.showDocumentIcons !== false &&
          (model.isDocumentInvalid ? (
            <div
              aria-hidden="true"
              className="mx-auto my-8 grid size-16 place-items-center rounded-full border-2 border-error text-4xl text-error"
            >
              <slot name="scanner-icon-error" aria-hidden="true">
                ×
              </slot>
            </div>
          ) : (
            <Art profile={model.selected} side={model.side} icon={ScannerIcon.Error} />
          ))}
        <ScannerErrorDetails
          problem={model.screenProblem}
          showCode={model.showErrorCode}
          className={paragraph}
        />
        {model.error && !model.currentProblem && (
          <p role="alert" className={paragraph}>
            {model.error}
          </p>
        )}
      </Panel>
      <Footer>
        <ScannerButton
          className={primary}
          onClick={() => void model.retryFromError(requestNewSession)}
          disabled={model.busy}
        >
          {model.texts.retryDocument}
        </ScannerButton>
        {model.canRetryDocument && (
          <ScannerButton className={subtle} onClick={model.cancel} disabled={model.busy}>
            {model.texts.cancel}
          </ScannerButton>
        )}
      </Footer>
    </>
  );
}
