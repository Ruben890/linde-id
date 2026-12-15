import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { decodeAcknowledgement, decodeSecret } from '../api/decoding/session-responses.js';
import {
  decodeWorkspacePermissions,
  decodeWorkspaceVariables,
  WorkspacePermission,
} from '../models/workspace.js';

export function useWorkspaceVariables(client: AdminClient, id: string) {
  const base = `admin/workspace/environments/${id}`;
  const [permissions, setPermissions] = useState(0);
  const [names, setNames] = useState<string[]>([]);
  const [revealed, setRevealed] = useState<{ name: string; value: string }>();
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const load = useCallback(async () => {
    const granted = await client.request(`${base}/permissions`, decodeWorkspacePermissions);
    setPermissions(granted);
    setNames(
      granted & WorkspacePermission.ListVariables
        ? await client.request(`${base}/variables`, decodeWorkspaceVariables)
        : [],
    );
  }, [base, client]);

  useEffect(() => {
    void load()
      .then(() => setLoaded(true))
      .catch(() => setMessage('No pudimos cargar las variables.'));
  }, [load]);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    setBusy(true);
    setMessage('');
    try {
      await client.request(`${base}/variables`, decodeAcknowledgement, {
        name: data.get('name'),
        value: data.get('value'),
      });
      form.reset();
      setEditing(false);
      setRevealed(undefined);
      await load();
      setMessage('Variable guardada.');
    } catch {
      setMessage('No pudimos guardar la variable.');
    } finally {
      setBusy(false);
    }
  }

  async function view(name: string) {
    setRevealed(undefined);
    try {
      setRevealed({ name, value: await client.request(`${base}/variables/view`, decodeSecret, { name }) });
    } catch {
      setMessage('No pudimos mostrar el valor.');
    }
  }

  async function copy(name: string) {
    setMessage('');
    try {
      if (!window.isSecureContext || !navigator.clipboard || typeof ClipboardItem === 'undefined') {
        throw new Error('CLIPBOARD_UNAVAILABLE');
      }
      const text = client
        .request(`${base}/variables/copy`, decodeSecret, { name })
        .then((value) => new Blob([value], { type: 'text/plain' }));
      await navigator.clipboard.write([new ClipboardItem({ 'text/plain': text })]);
      setMessage('Valor copiado.');
    } catch {
      setMessage('No pudimos copiar el valor.');
    }
  }

  return {
    names,
    editing,
    loaded,
    setEditing,
    revealed,
    message,
    busy,
    canWrite: Boolean(permissions & WorkspacePermission.WriteVariables),
    canView: Boolean(permissions & WorkspacePermission.ViewVariableValue),
    canCopy: Boolean(permissions & WorkspacePermission.CopyVariableValue),
    save,
    view,
    copy,
    hide: () => setRevealed(undefined),
  };
}
