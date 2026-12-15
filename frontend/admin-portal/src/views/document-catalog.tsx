import type { JSX } from 'react';
import type { AdminModel } from '../hooks/use-admin.js';
import { useDocumentCatalog } from '../hooks/use-document-catalog.js';
import { catalogKindLabels, catalogSideLabels } from '../models/document-catalog.js';

export function DocumentCatalog({ model }: { model: AdminModel }): JSX.Element {
  const catalog = useDocumentCatalog(model.client);
  return (
    <section className="space-y-4">
      <h1 className="text-3xl font-semibold">Catálogo de documentos</h1>
      <p role="status">{catalog.message}</p>
      <div className="overflow-x-auto">
        <table className="table">
          <caption className="sr-only">Perfiles, ediciones y tags disponibles</caption>
          <thead>
            <tr>
              <th scope="col">Tag</th>
              <th scope="col">País y tipo</th>
              <th scope="col">Perfil y edición</th>
              <th scope="col">Lado</th>
              <th scope="col">Disponibilidad</th>
            </tr>
          </thead>
          <tbody>
            {catalog.tags.map((tag) => (
              <tr key={tag.id}>
                <th scope="row">{tag.id}</th>
                <td>
                  {tag.country} · {catalogKindLabels[tag.kind]}
                </td>
                <td>
                  {tag.profileName ?? '—'} {tag.edition}
                </td>
                <td>{catalogSideLabels[tag.side] ?? '—'}</td>
                <td>
                  <button
                    className="btn btn-outline btn-sm"
                    disabled={catalog.busy}
                    onClick={() => void catalog.setAvailability(tag)}
                  >
                    {tag.isEnabled ? 'Desactivar' : 'Activar'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
