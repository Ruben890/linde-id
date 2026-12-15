import { ScannerButton } from '../components/scanner-button.js';
import { ScannerValidationStatus } from '../components/scanner-validation-status.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer } from '../components/screen-layout.js';
import { useValidationLoading } from '../hooks/use-validation-loading.js';
import { heading, paragraph, primary, subtle } from '../styles/view-classes.js';

export function LoadingScreen(props: ScannerScreenProps): JSX.Element {
  const { model } = props;
  const message = useValidationLoading(props);
  return (
    <>
      <Panel>
        <h2 tabIndex={-1} className={heading}>
          {model.validationTitle}
        </h2>
        <ScannerValidationStatus
          label={model.validationTitle}
          message={message}
          loading={!model.canPrepareLiveness}
          className={paragraph}
        />
        {model.validationWaiting && !model.canPrepareLiveness && (
          <p className={paragraph}>{model.texts.validationWaiting}</p>
        )}
      </Panel>
      <Footer>
        {model.canPrepareLiveness && (
          <ScannerButton className={primary} onClick={model.prepareLiveness}>
            {model.texts.validationNext}
          </ScannerButton>
        )}
        <ScannerButton className={subtle} onClick={model.cancel}>
          {model.texts.cancel}
        </ScannerButton>
      </Footer>
    </>
  );
}
