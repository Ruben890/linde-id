import {
  CatalogDocumentKind,
  catalogKindLabels,
  type AppDocumentRule,
  type CatalogTag,
} from './document-catalog.js';

export interface DocumentOption extends AppDocumentRule {
  key: string;
  label: string;
  available: boolean;
}

export function documentOptions(tags: CatalogTag[]): DocumentOption[] {
  const editions = new Map<string, CatalogTag[]>();
  for (const tag of tags) {
    const key =
      tag.profile && tag.edition ? [tag.country, tag.kind, tag.profile, tag.edition].join('/') : tag.id;
    editions.set(key, [...(editions.get(key) ?? []), tag]);
  }

  const options = [...editions].map(([key, group]): DocumentOption => {
    const first = group[0]!;
    return {
      key,
      label:
        [first.profileName ?? catalogKindLabels[first.kind], first.edition].filter(Boolean).join(' ') ||
        first.id,
      country: first.country,
      kind: first.kind,
      tags: group.map((tag) => tag.id),
      available: group.every((tag) => tag.isEnabled),
    };
  });
  const passportCountries = ['*', ...new Set(tags.map((tag) => tag.country))];
  return [
    ...options,
    ...passportCountries.map(
      (country): DocumentOption => ({
        key: `passport/${country}`,
        label:
          country === 'DOM'
            ? 'Pasaporte dominicano'
            : `Pasaporte · ${country === '*' ? 'todos los países' : country}`,
        country,
        kind: CatalogDocumentKind.Passport,
        tags: null,
        available: true,
      }),
    ),
  ];
}

function matchingRule(option: DocumentOption, rule: AppDocumentRule): boolean {
  return option.country === rule.country && option.kind === rule.kind;
}

export function hasDocumentOption(rules: AppDocumentRule[] | null, option: DocumentOption): boolean {
  const rule = rules?.find((item) => matchingRule(option, item));
  if (!rule) return rules === null;
  if (option.tags === null) return rule.tags === null;
  return rule.tags === null || option.tags.every((tag) => rule.tags?.includes(tag));
}

export function toggleDocumentOption(
  rules: AppDocumentRule[],
  option: DocumentOption,
  selected: boolean,
  options: DocumentOption[],
): AppDocumentRule[] {
  const existing = rules.find((rule) => matchingRule(option, rule));
  const remaining = rules.filter((rule) => !matchingRule(option, rule));
  const { country, kind } = option;
  if (option.tags === null) return selected ? [...remaining, { country, kind, tags: null }] : remaining;

  const optionTags = option.tags;
  const previousTags =
    existing?.tags === null
      ? options
          .filter((item) => matchingRule(option, item) && item.available)
          .flatMap((item) => item.tags ?? [])
      : (existing?.tags ?? []);
  const tags = selected
    ? [...new Set([...previousTags, ...optionTags])]
    : previousTags.filter((id) => !optionTags.includes(id));
  // Preserve an empty exact rule so a broader wildcard cannot re-enable the removed country.
  return [...remaining, { country, kind, tags }];
}

const countryLabels: Readonly<Record<string, string>> = {
  DOM: 'República Dominicana',
  '*': 'Cualquier país',
};

export function groupDocumentOptions(options: DocumentOption[]) {
  const countries = new Map<string, DocumentOption[]>();
  for (const option of options) {
    const documents = countries.get(option.country) ?? [];
    documents.push(option);
    countries.set(option.country, documents);
  }

  const groups = [...countries].map(([country, documents]) => ({
    country,
    label: countryLabels[country] ?? country,
    documents,
  }));
  return groups.sort((first, second) => {
    const scopeOrder = Number(first.country === '*') - Number(second.country === '*');
    return scopeOrder || first.label.localeCompare(second.label, 'es');
  });
}
