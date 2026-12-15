import { ScannerButton } from '../components/scanner-button.js';
import { ScannerPhotoPreview } from '../components/scanner-photo-preview.js';
import { ScannerCaptureProgress } from '../components/scanner-capture-progress.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow } from '../components/screen-layout.js';
import { primary, secondary, subtle, heading, paragraph } from '../styles/view-classes.js';

export function ReviewScreen({ model, scanner }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        {!model.awaitingPhoto && <Eyebrow>{model.texts.reviewStep}</Eyebrow>}
        <h2 tabIndex={-1} className={heading}>
          {model.reviewTitle}
        </h2>
        <p className={paragraph}>{model.reviewDescription}</p>
        {model.isPassportPage && !model.awaitingPhoto && (
          <p className="mb-4 text-sm">{model.texts.passportReviewHint}</p>
        )}
        <ScannerPhotoPreview src={scanner?.previewUrl} alt={model.reviewImageAlt} />
        {!model.awaitingPhoto && (
          <div className="my-3.5 rounded-xl bg-[var(--scanner-soft)] px-3.5 py-2.5 text-[13px] text-primary">
            {model.texts.previewReady}
          </div>
        )}
        {model.awaitingPhoto ? (
          <ScannerCaptureProgress
            label={model.reviewMessage}
            className="mt-4 flex items-center gap-3 text-sm"
            barClassName="w-20 shrink-0"
          />
        ) : (
          <p className="text-xs" role="status">
            {model.reviewMessage}
          </p>
        )}
      </Panel>
      <Footer>
        {!model.awaitingPhoto && (
          <>
            <ScannerButton type="button" className={primary} onClick={model.confirm} disabled={model.busy}>
              {model.texts.confirmPhoto}
            </ScannerButton>
            {model.canRetakePhoto ? (
              <ScannerButton type="button" className={secondary} onClick={model.retake} disabled={model.busy}>
                {model.texts.retake}
              </ScannerButton>
            ) : (
              <ScannerButton type="button" className={subtle} onClick={model.cancel} disabled={model.busy}>
                {model.texts.cancel}
              </ScannerButton>
            )}
          </>
        )}
        {model.awaitingPhoto && (
          <ScannerButton type="button" className={subtle} onClick={model.cancel}>
            {model.texts.cancel}
          </ScannerButton>
        )}
      </Footer>
    </>
  );
}
