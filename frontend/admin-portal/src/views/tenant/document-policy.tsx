import type { JSX } from 'react';
import {
  documentOptions,
  groupDocumentOptions,
  hasDocumentOption,
  toggleDocumentOption,
} from '../../models/document-options.js';
import type { AdminClient } from '../../api/admin-client.js';
import { useDocumentCatalog } from '../../hooks/use-document-catalog.js';
import { useDocumentPolicy } from '../../hooks/use-document-policy.js';
import { CatalogDocumentKind, catalogKindLabels, catalogSideLabels } from '../../models/document-catalog.js';

export function DocumentPolicy({ client, tenantId }: { client: AdminClient; tenantId: string }): JSX.Element {
  const catalog = useDocumentCatalog(client);
  const policy = useDocumentPolicy(client, tenantId);
  const options = documentOptions(catalog.tags);
  const groups = groupDocumentOptions(options);
  return (
    <section className="grid max-w-5xl gap-5 rounded-2xl border border-base-300 bg-base-100 p-5 sm:p-7">
      <h2 className="text-xl font-semibold">Documentos permitidos</h2>
      <p className="text-sm text-base-content/70">
        Elige qué documentos puede aceptar esta App en el entorno seleccionado.
      </p>
      <p role="status" className="empty:hidden">
        {policy.message || catalog.message}
      </p>
      <fieldset className="grid gap-5" disabled={!policy.ready || policy.saving || catalog.busy}>
        <legend className="sr-only">Política documental del entorno</legend>
        <label className="flex items-center gap-3 rounded-xl bg-base-200 p-4 font-medium">
          <input
            className="checkbox checkbox-primary"
            type="checkbox"
            checked={policy.rules === null}
            onChange={(event) => policy.setRules(event.currentTarget.checked ? null : [])}
          />
          Permitir todos los documentos soportados
        </label>
        {policy.rules === null && (
          <p className="text-sm text-base-content/70">
            Desactiva esta opción para elegir documentos del catálogo.
          </p>
        )}
        {catalog.busy && <p role="status">Cargando catálogo…</p>}
        {!catalog.busy && !catalog.message && (
          <fieldset className="grid gap-5" disabled={policy.rules === null}>
            <legend className="mb-3 font-semibold">Catálogo disponible</legend>
            {groups.map((group) => (
              <fieldset
                key={group.country}
                className="min-w-0 rounded-xl border border-base-300 px-4 pb-4 pt-2"
              >
                <legend className="px-2 font-semibold">{group.label}</legend>
                <div className="grid gap-3 sm:grid-cols-2">
                  {group.documents.map((option) => (
                    <label
                      key={option.key}
                      className="flex min-w-0 items-start gap-3 rounded-xl border border-base-300 p-4 has-[:checked]:border-primary/50 has-[:checked]:bg-primary/5"
                    >
                      <input
                        type="checkbox"
                        className="checkbox checkbox-primary mt-0.5 shrink-0"
                        checked={hasDocumentOption(policy.rules, option) && option.available}
                        disabled={!option.available}
                        onChange={(event) =>
                          policy.setRules(
                            toggleDocumentOption(
                              policy.rules ?? [],
                              option,
                              event.currentTarget.checked,
                              options,
                            ),
                          )
                        }
                      />
                      <span className="min-w-0">
                        <strong className="block break-words">{option.label}</strong>
                        {option.tags?.length || !option.available ? (
                          <span className="text-xs text-base-content/70">
                            {option.tags?.length ? `${option.tags.length} tags` : ''}
                            {!option.available && ' · Deshabilitado en el catálogo'}
                          </span>
                        ) : null}
                      </span>
                    </label>
                  ))}
                </div>
              </fieldset>
            ))}
          </fieldset>
        )}
        {policy.rules !== null && (
          <details className="grid rounded-xl border border-base-300 p-4">
            <summary className="cursor-pointer font-medium text-primary">
              Reglas avanzadas y tags individuales
            </summary>
            <div className="mt-4 grid gap-4">
              {policy.rules?.map((rule, index) => (
                <fieldset key={index} className="space-y-3 rounded-lg border border-base-300 p-4">
                  <legend>Regla {index + 1}</legend>
                  <label className="grid gap-1">
                    País (ISO alfa-3 o *)
                    <input
                      className="input"
                      value={rule.country}
                      maxLength={3}
                      onChange={(event) =>
                        policy.update(index, {
                          ...rule,
                          country: event.currentTarget.value.toUpperCase(),
                          tags: rule.tags === null ? null : [],
                        })
                      }
                    />
                  </label>
                  <label className="grid gap-1">
                    Tipo de documento
                    <select
                      className="select"
                      value={rule.kind}
                      onChange={(event) => {
                        const kind = Object.values(CatalogDocumentKind).find(
                          (item) => item === event.currentTarget.value,
                        );
                        if (kind)
                          policy.update(index, { ...rule, kind, tags: rule.tags === null ? null : [] });
                      }}
                    >
                      {Object.entries(catalogKindLabels).map(([kind, label]) => (
                        <option key={kind} value={kind}>
                          {label}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label className="flex gap-2">
                    <input
                      type="checkbox"
                      checked={rule.tags === null}
                      onChange={(event) =>
                        policy.update(index, { ...rule, tags: event.currentTarget.checked ? null : [] })
                      }
                    />
                    Permitir todas las ediciones de este país y tipo
                  </label>
                  {rule.tags !== null &&
                    catalog.tags
                      .filter(
                        (tag) =>
                          tag.kind === rule.kind && (rule.country === '*' || rule.country === tag.country),
                      )
                      .map((tag) => (
                        <label key={tag.id} className="flex gap-2">
                          <input
                            type="checkbox"
                            checked={rule.tags?.includes(tag.id) ?? false}
                            disabled={!tag.isEnabled && !rule.tags?.includes(tag.id)}
                            onChange={(event) => {
                              const current = rule.tags ?? [];
                              policy.update(index, {
                                ...rule,
                                tags: event.currentTarget.checked
                                  ? [...current, tag.id]
                                  : current.filter((item) => item !== tag.id),
                              });
                            }}
                          />
                          {tag.edition} · {catalogSideLabels[tag.side] ?? tag.side} · {tag.id}
                        </label>
                      ))}
                  <button type="button" className="btn btn-ghost btn-sm" onClick={() => policy.remove(index)}>
                    Quitar regla
                  </button>
                </fieldset>
              ))}
              <button type="button" className="btn btn-outline justify-self-start" onClick={policy.add}>
                Añadir regla
              </button>
            </div>
          </details>
        )}
        <button
          type="button"
          className="btn btn-primary justify-self-start"
          onClick={() => void policy.save()}
        >
          Guardar política
        </button>
      </fieldset>
    </section>
  );
}
