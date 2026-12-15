import type { JSX, ReactNode } from 'react';

export function LoadingRegion({ label, children }: { label: string; children: ReactNode }): JSX.Element {
  return (
    <section aria-label={label} aria-busy="true" className="space-y-6">
      <progress aria-label={label} className="sr-only" />
      <div aria-hidden="true" className="space-y-6">
        {children}
      </div>
    </section>
  );
}
