import { Info } from '@phosphor-icons/react';
import type { JSX } from 'react';

export interface ScannerLivenessNoticeProps {
  title: string;
  description: string;
}

export function ScannerLivenessNotice({ title, description }: ScannerLivenessNoticeProps): JSX.Element {
  return (
    <div
      className="flex items-start gap-3 rounded-xl border border-base-300 bg-base-200 p-3.5 text-sm"
      role="status"
    >
      <Info size={20} className="mt-0.5 shrink-0 text-primary" aria-hidden="true" />
      <div>
        <p className="font-semibold">{title}</p>
        <p className="mt-1 leading-relaxed text-[var(--scanner-muted)]">{description}</p>
      </div>
    </div>
  );
}
