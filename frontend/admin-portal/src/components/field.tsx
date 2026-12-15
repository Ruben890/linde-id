import { useId, useState, type InputHTMLAttributes, type JSX } from 'react';
import { Info } from '@phosphor-icons/react';
interface Props extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  help?: string;
}

export function Field({ label, help, ...input }: Props): JSX.Element {
  const id = useId();
  const [expanded, setExpanded] = useState(false);
  return (
    <div className="grid gap-2">
      <div className="flex items-center gap-2">
        <label htmlFor={id} className="font-medium">
          {label}
        </label>
        {help && (
          <button
            type="button"
            className="btn btn-ghost btn-xs min-h-7"
            aria-label={`Información: ${label}`}
            aria-expanded={expanded}
            aria-controls={`${id}-help`}
            onClick={() => setExpanded(!expanded)}
          >
            <Info size={18} aria-hidden="true" />
          </button>
        )}
      </div>
      <input
        {...input}
        id={id}
        aria-describedby={help ? `${id}-help` : undefined}
        className="input w-full min-h-12 border border-base-content/30 bg-base-100 focus:border-primary focus:outline-2 focus:outline-offset-2 focus:outline-primary"
      />
      {help && (
        <p id={`${id}-help`} className={expanded ? 'text-sm text-base-content/70' : 'sr-only'}>
          {help}
        </p>
      )}
    </div>
  );
}
