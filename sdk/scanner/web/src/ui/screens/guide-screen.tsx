import { PassportPhotoPicker } from '../components/passport-photo-picker.js';
import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow, Hint } from '../components/screen-layout.js';
import { Art } from '../components/capture-art.js';
import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { primary, subtle, heading, paragraph } from '../styles/view-classes.js';

export function GuideScreen({ model, scanner, passportPhotoControls }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        <Eyebrow>{model.texts.guideStep}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.texts.guideTitle}
        </h2>
        <p className={paragraph}>
          {model.selected === DocumentProfile.Passport
            ? model.texts.guidePassport
            : model.texts.guideNationalId}
        </p>
        <slot name="scanner-icon-instructions">
          {scanner?.ui.showDocumentIcons !== false && (
            <Art profile={model.selected} side={CaptureSide.Front} />
          )}
        </slot>
        <Hint>{model.texts.guideHint}</Hint>
      </Panel>
      <Footer>
        {model.showPassportPhotoUpload ? (
          <PassportPhotoPicker model={model} controls={passportPhotoControls} />
        ) : (
          <ScannerButton className={primary} onClick={model.start} disabled={model.busy}>
            {model.texts.continueDevice}
          </ScannerButton>
        )}
        {!model.selectionConfirmed && (
          <ScannerButton className={subtle} onClick={model.next}>
            {model.texts.changeDocument}
          </ScannerButton>
        )}
      </Footer>
    </>
  );
}
