import type { JSX } from 'react';
import { LoadingRegion } from './loading-region.js';

export function AppSkeleton(): JSX.Element {
  return (
    <main className="min-h-screen grid place-items-center p-6 bg-base-200">
      <div className="card bg-base-100 shadow-sm w-full max-w-md p-8">
        <LoadingRegion label="Comprobando sesión">
          <div className="skeleton motion-reduce:animate-none h-6 w-48" />
          <div className="skeleton motion-reduce:animate-none h-9 w-64 max-w-full" />
          <div className="skeleton motion-reduce:animate-none h-6 w-full" />
          <div className="skeleton motion-reduce:animate-none h-20 w-full" />
          <div className="skeleton motion-reduce:animate-none h-20 w-full" />
          <div className="skeleton motion-reduce:animate-none h-12 w-full" />
        </LoadingRegion>
      </div>
    </main>
  );
}
