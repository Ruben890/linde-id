import type { JSX } from 'react';
import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { DocumentArt } from '../document-art.js';

export function CameraGuide({ profile, side }: { profile: DocumentProfile; side: CaptureSide }): JSX.Element {
  if (side === CaptureSide.Face) return <DocumentArt profile={profile} side={side} />;
  const height = profile === DocumentProfile.Passport ? 225 : 202;
  return (
    <svg viewBox={`0 0 320 ${height}`} fill="none" aria-hidden="true" className="h-full w-full">
      <rect x="3" y="3" width="314" height={height - 6} rx="12" stroke="currentColor" strokeWidth="3" />
      {side === CaptureSide.Front && (
        <g opacity=".5" stroke="currentColor" strokeWidth="2">
          <rect x="22" y="46" width="80" height="108" rx="6" />
          <circle cx="62" cy="82" r="17" />
          <path d="M34 138c0-38 56-38 56 0M124 54h166M124 82h140M124 110h160M124 138h110" />
        </g>
      )}
      <path
        d={`M22 ${height - 29}h276M22 ${height - 18}h276`}
        opacity=".5"
        stroke="currentColor"
        strokeWidth="2"
      />
    </svg>
  );
}
