import { useId, useRef, useState, type FormEvent } from 'react';
import { validDocumentNumber } from '../../configuration/document-number.js';
import { DocumentProfile } from '../../contracts/types.js';
import type { ScannerViewModel } from '../scanner-view-model.js';

export function useDocumentNumber(model: ScannerViewModel) {
  const id = useId();
  const input = useRef<HTMLInputElement>(null);
  const [invalid, setInvalid] = useState(false);
  const label =
    model.selected === DocumentProfile.Passport
      ? model.texts.passportNumberLabel
      : model.texts.nationalIdNumberLabel;
  const hint =
    model.selected === DocumentProfile.Passport
      ? `${model.texts.documentNumberHint} ${model.texts.passportNumberHint}`
      : model.texts.documentNumberHint;

  function submit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    const value = input.current?.value ?? '';
    if (!validDocumentNumber(value) || !/^[0-9]+$/.test(value)) {
      setInvalid(true);
      input.current?.focus();
      return;
    }
    model.declareNumber(value);
  }

  function clearError(event: FormEvent<HTMLInputElement>): void {
    const field = event.currentTarget;
    const cursor = field.selectionStart ?? field.value.length;
    const position = field.value.slice(0, cursor).replace(/[^0-9]/g, '').length;
    const digits = field.value.replace(/[^0-9]/g, '');
    if (digits !== field.value) {
      field.value = digits;
      field.setSelectionRange(position, position);
    }
    if (invalid) setInvalid(false);
  }

  function showError(): void {
    setInvalid(true);
  }

  return { id, input, invalid, label, hint, submit, clearError, showError };
}
