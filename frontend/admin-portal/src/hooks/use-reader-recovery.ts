import { decodeReaders } from '../api/decoding/company-responses.js';
import type { Reader } from '../models/reader.js';
import { useEffect, useState } from 'react';
import { Action } from '../models/contracts.js';
import type { AdminModel } from './use-admin.js';
import { text, useForm } from './use-form.js';

export function useReaderRecovery(model: AdminModel) {
  const [readers, setReaders] = useState<Reader[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const tenant = model.tenant!.id;
  useEffect(() => {
    setLoading(true);
    setError('');
    void model.client
      .request(`admin/tenants/${tenant}/readers`, decodeReaders)
      .then(setReaders)
      .catch(() => setError('No se pudieron cargar las cuentas de organización.'))
      .finally(() => setLoading(false));
  }, [model.client, tenant, model.message]);
  const form = useForm(async (data, key) =>
    model.execute(
      {
        action: Action.ResetReaderPassword,
        tenantId: tenant,
        accountId: text(data, 'account'),
        password: text(data, 'password'),
      },
      key,
    ),
  );
  return { readers, form, loading, error };
}
