import { decodeConnector, decodeConnectors } from '../api/decoding/connector-responses.js';
import { decodeAcknowledgement } from '../api/decoding/session-responses.js';
import { useCallback, useEffect, useState } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { copyCredential } from '../api/copy-credential.js';
import type { ConnectorKey } from '../models/connector-key.js';

export function useConnectors(client: AdminClient, tenant: string) {
  const [keys, setKeys] = useState<ConnectorKey[]>([]);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const load = useCallback(async (): Promise<void> => {
    setKeys(await client.request(`admin/connectors/${tenant}`, decodeConnectors));
  }, [client, tenant]);

  const run = async (work: () => Promise<void>): Promise<void> => {
    setBusy(true);
    setMessage('');
    try {
      await work();
      await load();
    } catch {
      setMessage('No se pudo completar la operación. Comprueba que Gateway está habilitado.');
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => {
    setLoading(true);
    void load()
      .catch(() => setMessage('Gateway no disponible en este entorno.'))
      .finally(() => setLoading(false));
  }, [load]);

  const issue = (replaceCredentialId?: string): void => {
    void run(async () => {
      await client.request(
        'admin/connectors/issue',
        decodeConnector,
        { tenantId: tenant, replaceCredentialId, days: 30 },
        crypto.randomUUID(),
      );
      setMessage('Credencial de conector emitida. Vigencia: 30 días.');
    });
  };

  const copy = (key: ConnectorKey): void => {
    void run(async () => {
      await copyCredential(client, `admin/connectors/${tenant}/${key.id}/copy`);
      setMessage('Credencial copiada.');
    });
  };

  const revoke = (key: ConnectorKey): void => {
    void run(async () => {
      await client.request(`admin/connectors/${tenant}/${key.id}/revoke`, decodeAcknowledgement, {});
      setMessage('Credencial revocada.');
    });
  };

  return {
    keys,
    message,
    busy,
    loading,
    create: () => issue(),
    rotate: (key: ConnectorKey) => issue(key.id),
    copy,
    revoke,
  };
}
