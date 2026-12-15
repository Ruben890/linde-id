import { LoadingRegion } from './loading/loading-region.js';
import { TableSkeleton } from './loading/table-skeleton.js';
import type { JSX } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { CredentialDetails, CredentialDetailsTopic } from './credential-details.js';
import { useConnectors } from '../hooks/use-connectors.js';

export function ConnectorKeys({ client, tenant }: { client: AdminClient; tenant: string }): JSX.Element {
  const model = useConnectors(client, tenant);
  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h2 className="text-xl font-semibold">Conectores</h2>
          <p className="mt-2 text-sm text-base-content/70">
            Autoriza al conector que responde solicitudes de validación en este entorno.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <CredentialDetails topic={CredentialDetailsTopic.Connector} />
          <button
            type="button"
            className="btn btn-primary"
            disabled={model.busy || model.loading}
            onClick={model.create}
          >
            Crear conector · 30 días
          </button>
        </div>
      </div>
      <p role="status">{model.message}</p>
      {model.loading ? (
        <LoadingRegion label="Cargando conectores">
          <TableSkeleton columns={3} />
        </LoadingRegion>
      ) : (
        <div className="overflow-x-auto">
          <table className="table">
            <thead>
              <tr>
                <th>Conector</th>
                <th>Credencial</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              {model.keys.map((key) => (
                <tr key={key.id}>
                  <td className="font-mono text-xs">{key.connectorId}</td>
                  <td>{key.revoked ? 'Revocada' : 'Emitida'}</td>
                  <td>
                    <div className="flex flex-wrap gap-2">
                      <button className="btn btn-sm" disabled={key.revoked} onClick={() => model.copy(key)}>
                        Copiar token
                      </button>
                      <button
                        className="btn btn-sm"
                        disabled={key.revoked || model.busy}
                        onClick={() => model.rotate(key)}
                      >
                        Rotar token
                      </button>
                      <button
                        className="btn btn-sm"
                        disabled={key.revoked || model.busy}
                        onClick={() => model.revoke(key)}
                      >
                        Revocar token
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
