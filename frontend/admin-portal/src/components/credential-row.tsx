import type { JSX } from 'react';
import { Copy } from '@phosphor-icons/react';
import { CredentialScope, type Credential } from '../models/contracts.js';
import type { AdminModel } from '../hooks/use-admin.js';
import { useCredentialRow } from '../hooks/use-credential-row.js';

interface Props {
  model: AdminModel;
  credential: Credential;
  admin: boolean;
}

export function CredentialRow({ model, credential, admin }: Props): JSX.Element {
  const row = useCredentialRow(model, credential);
  return (
    <tr>
      <th scope="row" className="font-mono text-xs font-normal">
        {credential.id}
      </th>
      <td>
        {credential.scopes === CredentialScope.AllVerifications ? 'Crear y consultar' : credential.scopes}
      </td>
      <td>{row.expiration}</td>
      <td>{row.status}</td>
      <td>
        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            className="btn btn-sm"
            disabled={model.busy || !credential.canCopy}
            onClick={row.copy}
          >
            <Copy aria-hidden="true" size={18} />
            Copiar clave
          </button>
          {admin && !credential.revoked && (
            <>
              <button
                type="button"
                className="btn btn-sm btn-outline"
                disabled={model.busy}
                onClick={row.rotate}
              >
                Rotar
              </button>
              <button
                type="button"
                className="btn btn-sm btn-outline"
                disabled={model.busy}
                onClick={row.revoke}
              >
                Revocar
              </button>
            </>
          )}
        </div>
      </td>
    </tr>
  );
}
