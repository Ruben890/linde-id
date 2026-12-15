import type { JSX } from 'react';
import { useScannerLogo } from '../hooks/use-scanner-logo.js';
import type { ScannerHeaderProps } from '../contracts/ui-components.js';

export function ScannerHeader({ texts, scanner }: ScannerHeaderProps): JSX.Element {
  const logo = useScannerLogo(scanner?.ui.logoUrl, scanner?.ui.logoFile);
  return (
    <header className="flex items-center justify-between gap-3 px-6 pt-6 pb-3">
      <div className="flex items-center gap-2 text-[13px] font-bold tracking-wide">
        {logo ? (
          <img
            src={logo}
            alt={texts.brand}
            referrerPolicy="no-referrer"
            className="max-h-9 max-w-32 object-contain"
          />
        ) : (
          <svg className="size-[22px] text-primary" viewBox="0 0 24 24" fill="none" aria-hidden="true">
            <path d="M12 3 4 6v6c0 5 8 9 8 9s8-4 8-9V6l-8-3Z" stroke="currentColor" strokeWidth="1.7" />
            <path d="m8 12 3 3 5-6" stroke="currentColor" strokeWidth="1.7" />
          </svg>
        )}
        {texts.brand}
      </div>
      <span className="badge badge-soft text-[11px]">{texts.badge}</span>
    </header>
  );
}
