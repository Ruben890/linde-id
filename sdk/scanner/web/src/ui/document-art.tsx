import { faceFrameOval } from '../capture/document-outline.js';
import type { JSX } from 'react';
import { CaptureSide, DocumentProfile } from '../contracts/types.js';

// Semantic capture guides requested by the user; no real identity or biometric data.
export function DocumentArt({ profile, side }: { profile: DocumentProfile; side: CaptureSide }): JSX.Element {
  if (side === CaptureSide.Face) {
    return (
      <svg viewBox="0 0 320 240" fill="none" aria-hidden="true">
        <ellipse {...faceFrameOval} stroke="currentColor" strokeWidth="3" strokeDasharray="8 7" />
        <path
          d="M112 113c0-34 16-58 48-58s48 24 48 58c0 38-21 66-48 66s-48-28-48-66ZM88 230c4-33 31-47 72-47s68 14 72 47"
          stroke="currentColor"
          strokeWidth="3"
        />
        <path
          d="M137 113h3m40 0h3m-36 32q13 10 26 0"
          stroke="currentColor"
          strokeWidth="5"
          strokeLinecap="round"
        />
      </svg>
    );
  }
  if (profile === DocumentProfile.Passport) {
    return (
      <svg viewBox="0 0 320 240" fill="none" aria-hidden="true">
        <rect
          x="58"
          y="20"
          width="204"
          height="200"
          rx="15"
          fill="var(--scanner-soft)"
          stroke="currentColor"
          strokeWidth="3"
        />
        <path d="M74 52h172M74 182h172M74 193h172M74 204h172" stroke="currentColor" strokeWidth="3" />
        <rect x="78" y="70" width="60" height="86" rx="5" stroke="currentColor" strokeWidth="2" />
        <circle cx="108" cy="101" r="12" stroke="currentColor" strokeWidth="2" />
        <path
          d="M89 143c0-26 38-26 38 0M156 80h80m-80 18h65m-65 18h80m-80 18h50m-50 18h70"
          stroke="currentColor"
          strokeWidth="3"
          strokeLinecap="round"
        />
      </svg>
    );
  }
  if (side === CaptureSide.Back) {
    return (
      <svg viewBox="0 0 320 240" fill="none" aria-hidden="true">
        <rect
          x="25"
          y="38"
          width="270"
          height="170"
          rx="16"
          fill="var(--scanner-soft)"
          stroke="currentColor"
          strokeWidth="3"
        />
        <path
          d="M48 72h222M48 96h146M48 114h116M48 161h222m-222 12h222m-222 12h222"
          stroke="currentColor"
          strokeWidth="3"
        />
        <path
          d="M224 98v37m8-37v37m10-37v37m6-37v37m10-37v37m9-37v37"
          stroke="currentColor"
          strokeWidth="4"
        />
      </svg>
    );
  }
  return (
    <svg viewBox="0 0 320 240" fill="none" aria-hidden="true">
      <rect
        x="25"
        y="38"
        width="270"
        height="170"
        rx="16"
        fill="var(--scanner-soft)"
        stroke="currentColor"
        strokeWidth="3"
      />
      <path d="M48 67h222" stroke="currentColor" strokeWidth="3" />
      <rect x="48" y="87" width="74" height="92" rx="7" stroke="currentColor" strokeWidth="2" />
      <circle cx="85" cy="116" r="14" stroke="currentColor" strokeWidth="2" />
      <path
        d="M61 164c0-29 48-29 48 0M144 99h124m-124 22h87m-87 22h108m-108 22h64"
        stroke="currentColor"
        strokeWidth="3"
        strokeLinecap="round"
      />
      <path
        d="M10 66V26h40m220 0h40v40M10 181v40h40m220 0h40v-40"
        stroke="currentColor"
        strokeWidth="3"
        strokeLinecap="round"
      />
    </svg>
  );
}
