import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow, Hint } from '../components/screen-layout.js';
import { Art } from '../components/capture-art.js';
import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { primary, heading, paragraph } from '../styles/view-classes.js';

export function WelcomeScreen({ model, scanner }: ScannerScreenProps): JSX.Element {
  return (
    <>
      <Panel>
        <Eyebrow>{model.texts.welcomeEyebrow}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.texts.welcomeTitle}
        </h2>
        <p className={paragraph}>{model.texts.welcomeDescription}</p>
        {scanner?.ui.showDocumentIcons !== false && (
          <Art profile={DocumentProfile.NationalId} side={CaptureSide.Front} />
        )}
        <ol
          role="list"
          className="mt-5 grid list-none gap-3 p-0 text-[13px] [&_li]:flex [&_li]:items-center [&_li]:gap-2.5"
        >
          {[model.texts.prepareDocument, model.texts.prepareLight, model.texts.prepareMobile].map(
            (label, index) => (
              <li key={label}>
                <span className="grid size-6 shrink-0 place-items-center rounded-full bg-[var(--scanner-soft)] text-[11px] font-bold text-primary">
                  {index + 1}
                </span>
                {label}
              </li>
            ),
          )}
        </ol>
      </Panel>
      <Footer>
        <ScannerButton className={primary} onClick={model.next}>
          {model.texts.begin}
        </ScannerButton>
        <Hint>{model.texts.permissionHint}</Hint>
      </Footer>
    </>
  );
}
