import type { JSX } from 'react';
import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { ScannerIcon } from '../../configuration/scanner-ui-options.js';
import { DocumentArt } from '../document-art.js';

export function Art({
  profile,
  side,
  icon,
}: {
  profile: DocumentProfile;
  side: CaptureSide;
  icon?: ScannerIcon;
}): JSX.Element {
  let name = icon ?? ScannerIcon.DocumentFront;
  if (!icon && profile === DocumentProfile.Passport) name = ScannerIcon.Passport;
  if (!icon && side === CaptureSide.Back) name = ScannerIcon.DocumentBack;
  if (!icon && side === CaptureSide.Face) name = ScannerIcon.Selfie;
  return (
    <div className="mx-auto my-5 w-full max-w-[285px] text-primary [&_svg]:block [&_svg]:w-full">
      <slot name={`scanner-icon-${name}`}>
        <DocumentArt profile={profile} side={side} />
      </slot>
    </div>
  );
}
