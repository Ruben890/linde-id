import type { JSX } from 'react';
import { ScannerButton } from '../components/scanner-button.js';
import { ScannerLivenessNotice } from '../components/scanner-liveness-notice.js';
import { ScannerLivenessPreparation } from '../components/scanner-liveness-preparation.js';
import { Panel, Footer } from '../components/screen-layout.js';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { secondary } from '../styles/view-classes.js';

export function LivenessScreen({ model }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        <slot name="liveness-preparation">
          <div part="liveness-preparation">
            <ScannerLivenessPreparation profile={model.selected} texts={model.texts} />
          </div>
          <div className="mt-4">
            <slot name="liveness-availability">
              <ScannerLivenessNotice
                title={model.texts.livenessDisabled}
                description={model.texts.livenessPending}
              />
            </slot>
          </div>
        </slot>
      </Panel>
      <Footer>
        <ScannerButton className={secondary} onClick={model.backToValidation}>
          {model.texts.livenessBack}
        </ScannerButton>
      </Footer>
    </>
  );
}
