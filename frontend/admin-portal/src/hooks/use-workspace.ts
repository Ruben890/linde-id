import { useCallback, useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { decodeAcknowledgement } from '../api/decoding/session-responses.js';
import {
  decodeWorkspace,
  decodeWorkspaceId,
  decodeWorkspaceManagement,
  WorkspaceSection,
  type WorkspaceGrantInput,
} from '../models/workspace.js';

const base = 'admin/workspace';
const managementPath = `${base}/management`;

export function useWorkspace(client: AdminClient, administrator: boolean) {
  const [workspace, setWorkspace] = useState<ReturnType<typeof decodeWorkspace>>();
  const [management, setManagement] = useState<ReturnType<typeof decodeWorkspaceManagement>>();
  const [selection, setSelection] = useState('');
  const [section, setSection] = useState(WorkspaceSection.Variables);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const load = useCallback(async () => {
    const [scope, permissions] = await Promise.all([
      client.request(base, decodeWorkspace),
      administrator ? client.request(managementPath, decodeWorkspaceManagement) : undefined,
    ]);
    setWorkspace(scope);
    setManagement(permissions);
  }, [client, administrator]);

  useEffect(() => {
    void load().catch(() => setMessage('No pudimos cargar las Apps y permisos.'));
  }, [load]);

  async function save(action: () => Promise<unknown>) {
    setBusy(true);
    setMessage('');
    try {
      await action();
      await load();
      setMessage('Cambios guardados.');
      return true;
    } catch {
      setMessage('No pudimos guardar los cambios. Comprueba los datos y vuelve a intentar.');
      return false;
    } finally {
      setBusy(false);
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>, action: (data: FormData) => Promise<unknown>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const saved = await save(() => action(data));
    if (saved) form.reset();
    return saved;
  }

  function createRole(event: FormEvent<HTMLFormElement>) {
    return submit(event, (data) =>
      client.request(`${managementPath}/roles`, decodeWorkspaceId, {
        name: data.get('name'),
        permissions: data.getAll('permissions').reduce<number>((mask, value) => mask | Number(value), 0),
        defaultEnvironment: data.get('defaultEnvironment') || null,
      }),
    );
  }

  function createUser(event: FormEvent<HTMLFormElement>) {
    return submit(event, (data) =>
      client.request(`${managementPath}/users`, decodeWorkspaceId, {
        username: data.get('username'),
        password: data.get('password'),
      }),
    );
  }

  function grant(input: WorkspaceGrantInput) {
    return save(() => client.request(`${managementPath}/grants`, decodeWorkspaceId, input));
  }

  function createEnvironment(event: FormEvent<HTMLFormElement>) {
    return submit(event, (data) =>
      client.request(`${managementPath}/apps/${String(data.get('appId'))}/environments`, decodeWorkspaceId, {
        environment: data.get('environment'),
      }),
    );
  }

  async function revoke(userId: string, environmentId: string) {
    setBusy(true);
    setMessage('');
    try {
      await client.request(
        `${managementPath}/grants/${userId}/${environmentId}/revoke`,
        decodeAcknowledgement,
        {},
      );
      await load();
      setMessage('Acceso revocado.');
    } catch {
      setMessage('No pudimos revocar el acceso.');
    } finally {
      setBusy(false);
    }
  }

  const environments = workspace?.environments ?? [];
  const apps = [...new Map(environments.map((item) => [item.appId, item])).values()];
  const active = environments.find((item) => item.id === selection) ?? environments[0];
  const users = new Map(management?.users.map((entry) => [entry.id, entry.username]));
  const roles = new Map(management?.roles.map((entry) => [entry.id, entry.name]));
  const scopeNames = new Map(environments.map((entry) => [entry.id, `${entry.name} · ${entry.environment}`]));
  const grants = (management?.grants ?? []).map((grant) => ({
    ...grant,
    label: [
      users.get(grant.userId) ?? grant.userId,
      scopeNames.get(grant.environmentId) ?? grant.environmentId,
      roles.get(grant.roleId) ?? grant.roleId,
    ].join(' · '),
  }));
  return {
    workspace,
    section,
    setSection,
    management,
    grants,
    scopes: environments,
    message,
    busy,
    active,
    apps,
    createRole,
    createUser,
    grant,
    createEnvironment,
    revoke,
    setSelection,
  };
}
