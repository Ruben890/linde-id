import { useEffect, useState } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { decodeCatalog, decodeTagAvailability, type CatalogTag } from '../models/document-catalog.js';

export function useDocumentCatalog(client: AdminClient) {
  const [tags, setTags] = useState<CatalogTag[]>([]);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(true);

  useEffect(() => {
    let active = true;
    void client
      .request('admin/document-tags', decodeCatalog)
      .then(
        (rows) => {
          if (active) setTags(rows);
        },
        () => {
          if (active) setMessage('No se pudo cargar el catálogo.');
        },
      )
      .finally(() => {
        if (active) setBusy(false);
      });
    return () => {
      active = false;
    };
  }, [client]);

  async function setAvailability(tag: CatalogTag): Promise<void> {
    setBusy(true);
    try {
      await client.request('admin/document-tags/availability', decodeTagAvailability, {
        id: tag.id,
        enabled: !tag.isEnabled,
      });
      setTags((current) =>
        current.map((row) => (row.id === tag.id ? { ...row, isEnabled: !row.isEnabled } : row)),
      );
      setMessage('Disponibilidad actualizada.');
    } catch {
      setMessage('No se pudo actualizar el tag.');
    } finally {
      setBusy(false);
    }
  }

  return { tags, message, busy, setAvailability };
}
