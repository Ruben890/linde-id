import type { JSX } from 'react';
import { Plus } from '@phosphor-icons/react';
import { deploymentEnvironmentLabels } from '../models/companies/app-filters.js';
import type { AdminModel } from '../hooks/use-admin.js';
import { useCompanies } from '../hooks/use-companies.js';
import { CompanyRegistration } from '../components/companies/company-registration.js';

export function Companies({ model }: { model: AdminModel }): JSX.Element {
  const companies = useCompanies(model);
  return (
    <section className="space-y-9">
      <header className="flex flex-wrap justify-between items-start gap-4">
        <div>
          <h1 className="text-3xl font-semibold">Apps</h1>
          <p className="mt-2 text-base-content/65">
            Gestiona claves, conectores y políticas por entorno de cada app.
          </p>
        </div>
        <button className="btn btn-primary h-12 px-5" onClick={companies.toggleCreate}>
          <Plus aria-hidden="true" size={18} />
          Crear app
        </button>
      </header>
      {companies.creating && <CompanyRegistration model={model} cancel={companies.cancelCreate} />}
      <div className="space-y-6">
        <search aria-label="Filtrar Apps">
          <form {...companies.search} className="flex flex-wrap items-end gap-4">
            <div className="grid gap-1">
              <label htmlFor="app-filter-name">Nombre exacto o ID de la App</label>
              <input
                className="input"
                id="app-filter-name"
                name="search"
                type="search"
                defaultValue={model.filters.search}
                maxLength={150}
              />
            </div>
            <div className="grid gap-1">
              <label htmlFor="app-filter-environment">Entorno</label>
              <select
                className="select"
                id="app-filter-environment"
                name="environment"
                defaultValue={model.filters.environment ?? ''}
              >
                <option value="">Todos los entornos</option>
                {Object.entries(deploymentEnvironmentLabels).map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </select>
            </div>
            <button type="submit" className="btn btn-outline" disabled={model.busy}>
              Buscar
            </button>
          </form>
        </search>
        <div className="overflow-x-auto">
          <table className="table">
            <caption className="sr-only">Aplicaciones y sus entornos</caption>
            <thead>
              <tr>
                <th scope="col">App</th>
                <th scope="col">Entorno</th>
                <th scope="col">Estado</th>
                <th scope="col">Duración de sesión</th>
                <th scope="col">Credenciales activas</th>
                <th scope="col">
                  <span className="sr-only">Acciones</span>
                </th>
              </tr>
            </thead>
            {companies.groups.map((group) => (
              <tbody key={group.environment}>
                <tr>
                  <th scope="rowgroup" colSpan={6} className="bg-base-200">
                    {group.label}
                  </th>
                </tr>
                {group.items.map((row) => (
                  <tr key={row.id}>
                    <th scope="row" className="font-medium">
                      {row.name}
                    </th>
                    <td>{group.label}</td>
                    <td>
                      <span className="badge badge-outline">{row.isEnabled ? 'Activa' : 'Suspendida'}</span>
                    </td>
                    <td>{row.sessionMinutes} min</td>
                    <td>{row.activeCredentials}</td>
                    <td>
                      <button
                        className="btn btn-ghost text-primary"
                        onClick={() => void model.select(row.id)}
                      >
                        Ver detalle
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            ))}
          </table>
        </div>
        {model.page.items.length === 0 && <p className="p-8">No hay apps para esta búsqueda.</p>}
        <footer className="pt-10 flex items-center justify-between gap-3">
          <p>
            {model.page.total} {model.page.total === 1 ? 'entorno' : 'entornos'} · Página {model.page.page}
          </p>
          <div className="join">
            <button
              className="btn join-item"
              disabled={model.busy || model.page.page === 1}
              onClick={companies.previous}
            >
              Anterior
            </button>
            <button
              className="btn join-item"
              disabled={model.busy || model.page.page * model.page.pageSize >= model.page.total}
              onClick={companies.next}
            >
              Siguiente
            </button>
          </div>
        </footer>
      </div>
    </section>
  );
}
