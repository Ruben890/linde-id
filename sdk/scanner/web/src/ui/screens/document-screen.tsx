import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow, Hint } from '../components/screen-layout.js';
import { DocumentOption } from '../components/document-option.js';
import { DocumentProfile } from '../../contracts/types.js';
import { primary, subtle, heading, paragraph } from '../styles/view-classes.js';

export function DocumentScreen({ model }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        <Eyebrow>{model.texts.documentStep}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.texts.documentTitle}
        </h2>
        <p className={paragraph}>{model.texts.documentDescription}</p>
        {model.enabledDocuments.includes(DocumentProfile.NationalId) && (
          <DocumentOption
            model={model}
            profile={DocumentProfile.NationalId}
            title={model.texts.nationalId}
            description={model.texts.nationalIdDescription}
          />
        )}
        {model.enabledDocuments.includes(DocumentProfile.Passport) && (
          <DocumentOption
            model={model}
            profile={DocumentProfile.Passport}
            title={model.texts.passport}
            description={model.texts.passportDescription}
          />
        )}
        <Hint>{model.texts.originalHint}</Hint>
      </Panel>
      <Footer>
        <ScannerButton className={primary} onClick={model.guide}>
          {model.texts.continue}
        </ScannerButton>
        <ScannerButton className={subtle} onClick={model.back}>
          {model.texts.back}
        </ScannerButton>
      </Footer>
    </>
  );
}
