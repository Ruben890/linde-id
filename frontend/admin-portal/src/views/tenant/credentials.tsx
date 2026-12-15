import { useId, type JSX } from 'react';
import { Key, Plus } from '@phosphor-icons/react';
import type { DeploymentEnvironment } from '../../models/contracts.js';
import type { AdminModel } from '../../hooks/use-admin.js';
import { useCredentialFilter } from '../../hooks/use-credential-filter.js';
import { environments } from '../../models/credentials/configuration.js';
import { CredentialDetails, CredentialDetailsTopic } from '../../components/credential-details.js';
import { CredentialRow } from '../../components/credential-row.js';

export function TenantCredentials({
  model,
  create,
  environment,
}: {
  model: AdminModel;
  create: () => void;
  environment: DeploymentEnvironment;
}): JSX.Element {
  const filter = useCredentialFilter(model.credentials, environment);
  const title = useId();
  return (
    <section className="card bg-base-100 border border-base-300 overflow-hidden">
      <div className="p-6 sm:p-8 space-y-6">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <h2 id={title} className="text-xl font-semibold">
              API keys
            </h2>
            <p className="text-sm text-base-content/70 mt-2">
              Claves ocultas, separadas por entorno. Cada copia se audita.
            </p>
          </div>
          <div className="flex flex-wrap gap-2">
            <CredentialDetails topic={CredentialDetailsTopic.ApiKey} />
            <button type="button" className="btn btn-primary" disabled={model.busy} onClick={create}>
              <Plus size={18} aria-hidden="true" />
              Generar API key
            </button>
          </div>
        </div>
        <div className="flex flex-wrap gap-2" role="group" aria-label="Filtrar claves por entorno">
          {environments.map(({ value, label }) => (
            <button
              key={value}
              type="button"
              className={filter.environment === value ? 'btn btn-neutral btn-sm' : 'btn btn-ghost btn-sm'}
              aria-pressed={filter.environment === value}
              onClick={() => filter.setEnvironment(value)}
            >
              {label}
            </button>
          ))}
        </div>
      </div>
      {filter.credentials.length === 0 ? (
        <div className="px-6 pb-10 pt-3 text-center space-y-3">
          <Key size={36} className="mx-auto text-primary" aria-hidden="true" />
          <h3 className="font-semibold">Aún no hay claves en este entorno</h3>
          <p className="text-sm text-base-content/70">
            Genera una clave para conectar el backend de la organización.
          </p>
        </div>
      ) : (
        <div className="overflow-auto max-h-[34rem]" tabIndex={0} role="region" aria-labelledby={title}>
          <table className="table">
            <caption className="sr-only">Credenciales del entorno seleccionado</caption>
            <thead className="sticky top-0 bg-base-200 z-10">
              <tr>
                {['Identificador', 'Permisos', 'Expiración', 'Estado', 'Acciones'].map((label) => (
                  <th scope="col" key={label}>
                    {label}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {filter.credentials.map((credential) => (
                <CredentialRow key={credential.id} credential={credential} model={model} admin />
              ))}
            </tbody>
          </table>
        </div>
      )}
      <p className="px-6 py-4 border-t border-base-300 text-xs text-base-content/65">
        Se muestran hasta 100 credenciales recientes de la App.
      </p>
    </section>
  );
}
