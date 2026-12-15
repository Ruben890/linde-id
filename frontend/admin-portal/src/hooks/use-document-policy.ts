import { useEffect, useState } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { CatalogDocumentKind, decodePolicy, type AppDocumentRule } from '../models/document-catalog.js';

export function useDocumentPolicy(client: AdminClient, tenantId: string) {
  const path = `admin/document-tags/policy/${tenantId}`;
  const [rules, setRules] = useState<AppDocumentRule[] | null>(null);
  const [message, setMessage] = useState('');
  const [ready, setReady] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let active = true;
    void client.request(path, decodePolicy).then(
      (policy) => {
        if (active) {
          setRules(policy.rules);
          setReady(true);
        }
      },
      () => {
        if (active) setMessage('No se pudo cargar la política.');
      },
    );
    return () => {
      active = false;
    };
  }, [client, path]);

  function update(index: number, rule: AppDocumentRule): void {
    setRules((current) => current?.map((item, position) => (position === index ? rule : item)) ?? null);
  }

  function add(): void {
    setRules((current) => [
      ...(current ?? []),
      { country: 'DOM', kind: CatalogDocumentKind.NationalId, tags: null },
    ]);
  }

  function remove(index: number): void {
    setRules((current) => current?.filter((_, position) => position !== index) ?? null);
  }

  async function save(): Promise<void> {
    setSaving(true);
    try {
      const result = await client.request(path, decodePolicy, { rules });
      setRules(result.rules);
      setMessage('Política guardada para este entorno.');
    } catch {
      setMessage('No se pudo guardar. Comprueba el país, el tipo y que las reglas no estén duplicadas.');
    } finally {
      setSaving(false);
    }
  }

  return { rules, setRules, ready, saving, message, update, add, remove, save };
}
