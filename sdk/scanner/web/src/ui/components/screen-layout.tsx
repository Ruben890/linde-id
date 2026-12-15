import type { JSX, ReactNode } from 'react';

export function Panel({ children }: { children: ReactNode }): JSX.Element {
  return <div className="flex-1 p-6">{children}</div>;
}

export function Footer({ children }: { children: ReactNode }): JSX.Element {
  return (
    <footer className="grid gap-2.5 bg-base-100 px-6 pt-[18px] pb-6 max-sm:pb-[max(24px,env(safe-area-inset-bottom))]">
      {children}
    </footer>
  );
}

export function Eyebrow({ children }: { children: ReactNode }): JSX.Element {
  return <p className="mb-3 text-[11px] font-bold tracking-[0.12em] text-primary uppercase">{children}</p>;
}

export function Hint({ children }: { children: ReactNode }): JSX.Element {
  return (
    <div className="flex items-start gap-2.5 rounded-xl bg-base-200 p-3.5 text-xs leading-relaxed text-[var(--scanner-muted)]">
      {children}
    </div>
  );
}
