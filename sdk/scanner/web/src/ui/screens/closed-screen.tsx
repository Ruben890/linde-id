import { SessionStatus } from '../../contracts/types.js';
import { ScannerIcon } from '../../configuration/scanner-ui-options.js';
import { AppReturnButton } from '../components/app-return-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Eyebrow } from '../components/screen-layout.js';
import { Art } from '../components/capture-art.js';
import { heading, paragraph } from '../styles/view-classes.js';

export function ClosedScreen({ model, scanner }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        <Eyebrow>{model.texts.closedStep}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.closedTitle}
        </h2>
        <p className={paragraph}>{model.closedDescription}</p>
        {scanner?.ui.showDocumentIcons !== false && (
          <Art
            profile={model.selected}
            side={model.side}
            icon={
              scanner?.sessionStatus === SessionStatus.Completed ? ScannerIcon.Success : ScannerIcon.Error
            }
          />
        )}
        <AppReturnButton scanner={scanner} />
      </Panel>
    </>
  );
}
