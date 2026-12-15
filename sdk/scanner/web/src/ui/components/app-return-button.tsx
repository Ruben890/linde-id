import { ScannerButton } from './scanner-button.js';
import type { JSX } from 'react';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';

/** Optional component; custom UIs may call scanner.openApp() from their own control. */
export function AppReturnButton({ scanner }: { scanner: LindeIdScanner | undefined }): JSX.Element | null {
  const configuration = scanner?.appReturn;
  if (!configuration?.showButton || !scanner?.canOpenApp) return null;
  return (
    <ScannerButton type="button" className="btn btn-primary w-full" onClick={() => scanner.openApp()}>
      {configuration.buttonText}
    </ScannerButton>
  );
}
