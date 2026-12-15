import { ScannerButton } from './scanner-button.js';
import type { JSX } from 'react';
import { CaptureSide, type DocumentProfile } from '../../contracts/types.js';
import { DocumentArt } from '../document-art.js';
import type { ScannerViewModel } from '../scanner-view-model.js';

export function DocumentOption({
  model,
  profile,
  title,
  description,
}: {
  model: ScannerViewModel;
  profile: DocumentProfile;
  title: string;
  description: string;
}): JSX.Element {
  return (
    <ScannerButton
      className="btn btn-outline my-3.5 flex h-auto min-h-24 w-full justify-start gap-4 rounded-xl border-base-300 bg-base-100 p-4 text-left aria-pressed:border-primary aria-pressed:bg-base-200"
      aria-pressed={model.selected === profile}
      onClick={() => model.select(profile)}
    >
      <span className="w-[76px] shrink-0 text-primary [&_svg]:w-full">
        <DocumentArt profile={profile} side={CaptureSide.Front} />
      </span>
      <span>
        <strong className="mb-1 block text-sm font-semibold">{title}</strong>
        <small className="text-xs font-normal text-[var(--scanner-muted)]">{description}</small>
      </span>
    </ScannerButton>
  );
}
