import type { JSX } from 'react';
import { LoadingRegion } from './loading-region.js';
import { TableSkeleton } from './table-skeleton.js';

export function TenantDetailSkeleton({ administrator }: { administrator: boolean }): JSX.Element {
  return (
    <LoadingRegion label="Cargando detalle de organización">
      {administrator && <div className="skeleton motion-reduce:animate-none h-12 w-48" />}
      <div className="skeleton motion-reduce:animate-none h-9 w-72 max-w-full" />
      <div className="skeleton motion-reduce:animate-none h-6 w-96 max-w-full" />
      <div className="skeleton motion-reduce:animate-none h-6 w-64" />
      {administrator && <div className="skeleton motion-reduce:animate-none h-24 w-full max-w-xl" />}
      <div className="skeleton motion-reduce:animate-none h-7 w-32" />
      <TableSkeleton columns={5} />
      {administrator && <div className="skeleton motion-reduce:animate-none h-72 w-full max-w-xl" />}
    </LoadingRegion>
  );
}
