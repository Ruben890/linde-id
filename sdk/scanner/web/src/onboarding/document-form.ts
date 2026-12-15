import { DocumentProfile } from '../contracts/types.js';
import type { ScannerTexts } from '../configuration/scanner-texts.js';
import type { DocumentInput } from './contracts.js';

export function documentForm(
  texts: ScannerTexts,
  profiles: readonly DocumentProfile[],
  submit: (profile: DocumentProfile, input: DocumentInput) => Promise<unknown>,
  onBackRequested?: () => void,
) {
  const form = document.createElement('form');
  form.autocomplete = 'off';
  const title = document.createElement('h2');
  title.textContent = texts.documentNumberTitle;
  const type = document.createElement('select');
  for (const profile of profiles) {
    const option = document.createElement('option');
    option.value = profile;
    option.textContent = profile === DocumentProfile.Passport ? texts.passport : texts.nationalId;
    type.append(option);
  }
  const number = document.createElement('input');
  number.required = true;
  number.maxLength = 40;
  number.autocomplete = 'off';
  const country = document.createElement('input');
  country.required = true;
  country.maxLength = 2;
  country.pattern = '[A-Za-z]{2}';
  country.autocomplete = 'off';
  const button = document.createElement('button');
  button.type = 'submit';
  button.textContent = texts.continue;
  const error = document.createElement('p');
  error.setAttribute('role', 'alert');
  form.append(
    title,
    field(texts.documentTitle, type),
    field(texts.documentNumberStep, number),
    field(texts.issuingCountryLabel, country),
    button,
    error,
  );
  if (onBackRequested) {
    const back = document.createElement('button');
    back.type = 'button';
    back.textContent = texts.onboardingBack;
    back.addEventListener('click', onBackRequested);
    form.append(back);
  }
  form.addEventListener('submit', (event) => {
    event.preventDefault();
    if (button.disabled) return;
    button.disabled = true;
    error.textContent = '';
    const profile =
      type.value === DocumentProfile.Passport ? DocumentProfile.Passport : DocumentProfile.NationalId;
    void submit(profile, { documentNumber: number.value, issuingCountry: country.value })
      .then(
        () => {
          number.value = '';
        },
        () => {
          error.textContent = texts.onboardingInputError;
        },
      )
      .finally(() => {
        button.disabled = false;
      });
  });
  return form;
}

function field(text: string, control: HTMLInputElement | HTMLSelectElement): HTMLLabelElement {
  const label = document.createElement('label');
  label.append(text, ' ', control);
  label.style.display = 'block';
  return label;
}
