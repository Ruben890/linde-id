import type { JSX } from 'react';
import { LoadingRegion } from './loading-region.js';
import { TableSkeleton } from './table-skeleton.js';

export function CompaniesSkeleton(): JSX.Element {
  return (
    <LoadingRegion label="Cargando organizaciones">
      <div className="flex justify-between gap-4">
        <div className="skeleton motion-reduce:animate-none h-12 w-64" />
        <div className="skeleton motion-reduce:animate-none h-15 w-48" />
      </div>
      <div className="skeleton motion-reduce:animate-none h-6 w-96 max-w-full" />
      <div className="skeleton motion-reduce:animate-none h-14 w-full max-w-xl" />
      <TableSkeleton columns={5} />
      <div className="skeleton motion-reduce:animate-none h-16 w-full" />
    </LoadingRegion>
  );
}
