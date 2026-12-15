import { ScannerButton } from '../components/scanner-button.js';
import type { JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Panel, Footer, Eyebrow } from '../components/screen-layout.js';
import { primary, subtle, heading, paragraph } from '../styles/view-classes.js';
import { useDocumentNumber } from '../hooks/use-document-number.js';

export function DocumentNumberScreen({ model }: ScannerScreenProps): JSX.Element {
  const field = useDocumentNumber(model);
  return (
    <form method="post" onSubmit={field.submit} className="flex flex-1 flex-col">
      <Panel>
        <Eyebrow>{model.texts.documentNumberStep}</Eyebrow>
        <h2 tabIndex={-1} className={heading}>
          {model.texts.documentNumberTitle}
        </h2>
        <p className={paragraph}>{model.texts.documentNumberDescription}</p>
        <label htmlFor={field.id} className="block font-semibold">
          {field.label}
        </label>
        <p id={`${field.id}-hint`} className={paragraph}>
          {field.hint}
        </p>
        <input
          id={field.id}
          ref={field.input}
          name="documentNumber"
          type="text"
          required
          minLength={2}
          maxLength={32}
          inputMode="numeric"
          pattern="[0-9]+"
          autoComplete="off"
          autoCorrect="off"
          autoCapitalize="none"
          spellCheck={false}
          enterKeyHint="next"
          aria-invalid={field.invalid}
          aria-describedby={`${field.id}-hint${field.invalid ? ` ${field.id}-error` : ''}`}
          onInput={field.clearError}
          onInvalid={field.showError}
          className="input w-full min-h-12 rounded-xl border border-solid px-4 border-[var(--scanner-muted)] bg-[var(--scanner-surface)] text-base focus-visible:outline-2 focus-visible:outline-[var(--scanner-primary)]"
        />
        {field.invalid && (
          <p id={`${field.id}-error`} className="text-[var(--scanner-error)]">
            {model.texts.documentNumberError}
          </p>
        )}
      </Panel>
      <Footer>
        <ScannerButton type="submit" className={primary}>
          {model.texts.continue}
        </ScannerButton>
        {!model.selectionConfirmed && (
          <ScannerButton type="button" className={subtle} onClick={model.next}>
            {model.texts.changeDocument}
          </ScannerButton>
        )}
      </Footer>
    </form>
  );
}
