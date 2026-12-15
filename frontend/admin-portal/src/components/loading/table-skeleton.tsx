import type { JSX } from 'react';

export function TableSkeleton({ columns }: { columns: number }): JSX.Element {
  return (
    <div className="overflow-x-auto">
      <div className="min-w-[36rem] space-y-6 py-4">
        {[0, 1, 2, 3].map((row) => (
          <div key={row} className="flex gap-6">
            {Array.from({ length: columns }, (_, column) => (
              <div key={column} className="skeleton motion-reduce:animate-none h-8 flex-1" />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}
