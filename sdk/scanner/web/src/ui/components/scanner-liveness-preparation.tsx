import { CheckCircle, DeviceMobileCamera, Sun, UserFocus } from '@phosphor-icons/react';
import type { JSX } from 'react';
import type { ScannerTexts } from '../../configuration/scanner-texts.js';
import { CaptureSide, type DocumentProfile } from '../../contracts/types.js';
import { DocumentArt } from '../document-art.js';
import { heading, paragraph } from '../styles/view-classes.js';

export interface ScannerLivenessPreparationProps {
  profile: DocumentProfile;
  texts: Pick<
    ScannerTexts,
    | 'livenessDocumentVerified'
    | 'livenessTitle'
    | 'livenessDescription'
    | 'livenessLight'
    | 'livenessFace'
    | 'livenessPosition'
  >;
}

export function ScannerLivenessPreparation({ profile, texts }: ScannerLivenessPreparationProps): JSX.Element {
  const tips = [
    { key: 'light', Icon: Sun, text: texts.livenessLight },
    { key: 'face', Icon: UserFocus, text: texts.livenessFace },
    { key: 'position', Icon: DeviceMobileCamera, text: texts.livenessPosition },
  ];

  return (
    <>
      <p className="mb-4 flex items-center gap-2 text-sm font-semibold text-primary">
        <CheckCircle size={20} weight="fill" aria-hidden="true" />
        {texts.livenessDocumentVerified}
      </p>
      <h2 className={heading} tabIndex={-1}>
        {texts.livenessTitle}
      </h2>
      <p className={paragraph}>{texts.livenessDescription}</p>
      <div
        className="mb-4 flex justify-center rounded-2xl bg-[var(--scanner-camera)] px-8 py-4 text-[var(--scanner-on-camera)]"
        aria-hidden="true"
      >
        <div className="w-36">
          <DocumentArt profile={profile} side={CaptureSide.Face} />
        </div>
      </div>
      <ul role="list" className="grid gap-3 py-2 text-sm">
        {tips.map(({ key, Icon, text }) => (
          <li key={key} className="flex items-center gap-3">
            <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-base-200 text-primary">
              <Icon size={19} aria-hidden="true" />
            </span>
            {text}
          </li>
        ))}
      </ul>
    </>
  );
}
