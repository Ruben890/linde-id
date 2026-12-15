import type { AppFilters } from '../models/companies/app-filters.js';
import { decodeTenant, decodeTenantPage, decodeCredentials } from '../api/decoding/company-responses.js';
import { decodeIdentity } from '../api/decoding/identity-response.js';
import { decodeAcknowledgement } from '../api/decoding/session-responses.js';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { adminPaths, appPath } from '../configuration/admin-paths.js';
import { AdminClient, ApiError } from '../api/admin-client.js';
import { copyCredential } from '../api/copy-credential.js';
import {
  Role,
  type Command,
  type Credential,
  type Identity,
  type Tenant,
  type TenantPage,
} from '../models/contracts.js';

export function useAdmin(client: AdminClient) {
  const [identity, setIdentity] = useState<Identity | null>(null);
  const [ready, setReady] = useState(false);
  const [loadingView, setLoadingView] = useState(false);
  const [detailFailed, setDetailFailed] = useState<string>();
  const navigate = useNavigate();
  const detailRequest = useRef(0);
  const [filters, setFilters] = useState<AppFilters>({ search: '' });
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const [page, setPage] = useState<TenantPage>({ items: [], total: 0, page: 1, pageSize: 25 });
  const [tenant, setTenant] = useState<Tenant | null>(null);
  const [credentials, setCredentials] = useState<Credential[]>([]);
  const run = useCallback(async (work: () => Promise<void>): Promise<void> => {
    setBusy(true);
    setMessage('');
    try {
      await work();
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        setIdentity(null);
        setMessage('La sesión terminó. Inicia sesión de nuevo.');
      } else if (error instanceof ApiError && error.status === 403) {
        setMessage('No tienes permiso para esta operación.');
      } else {
        setMessage(
          'No se pudo completar la operación. Comprueba los datos y la conexión antes de reintentar.',
        );
      }
    } finally {
      setBusy(false);
    }
  }, []);
  const load = useCallback(
    async (
      user: Identity,
      criteria: AppFilters = { search: '' },
      number = 1,
      showSkeleton = true,
    ): Promise<void> => {
      if (user.role !== Role.Administrator) return;
      if (showSkeleton) {
        setLoadingView(true);
      }
      try {
        const query = new URLSearchParams({ search: criteria.search, page: String(number) });
        if (criteria.environment) query.set('environment', criteria.environment);
        setPage(await client.request(`admin/tenants?${query}`, decodeTenantPage));
      } finally {
        if (showSkeleton) {
          setLoadingView(false);
        }
      }
    },
    [client],
  );
  useEffect(() => {
    let disposed = false;
    void (async () => {
      try {
        const user = await client.request('admin/me', decodeIdentity);
        await client.refreshCsrf();
        if (!disposed) {
          setIdentity(user);
          setReady(true);
          await load(user);
        }
      } catch {
        /* Login remains available when unauthenticated. */
      } finally {
        if (!disposed) {
          setReady(true);
        }
      }
    })();
    return () => {
      disposed = true;
    };
  }, [client, load]);

  const login = (username: string, password: string): Promise<void> =>
    run(async () => {
      await client.login(username, password);
      const user = await client.request('admin/me', decodeIdentity);
      setIdentity(user);
      await load(user);
    });

  const loadDetail = useCallback(
    async (id: string) => {
      const request = ++detailRequest.current;
      setDetailFailed(undefined);
      try {
        const [profile, keys] = await Promise.all([
          client.request(`admin/tenants/${encodeURIComponent(id)}`, decodeTenant),
          client.request(`admin/tenants/${encodeURIComponent(id)}/credentials`, decodeCredentials),
        ]);
        if (request === detailRequest.current) {
          setTenant(profile);
          setCredentials(keys);
        }
      } catch (error) {
        if (request === detailRequest.current) {
          setDetailFailed(id);
          throw error;
        }
      }
    },
    [client],
  );

  const loadApp = useCallback((id: string) => run(() => loadDetail(id)), [loadDetail, run]);

  const execute = async (command: Command, key: string): Promise<boolean> => {
    let success = false;
    await run(async () => {
      const receipt = await client.execute(command, key);
      if (identity) {
        await load(identity, filters, 1, false);
      }
      if (tenant?.id === receipt.tenantId) {
        await loadDetail(receipt.tenantId);
      } else {
        void navigate(appPath(receipt.tenantId));
      }
      setMessage(
        receipt.accountId
          ? `Acceso creado. Identificador de cuenta: ${receipt.accountId}`
          : 'Cambios guardados.',
      );
      success = true;
    });
    return success;
  };

  const copy = (credential: Credential): Promise<void> =>
    run(async () => {
      if (!tenant || !identity) {
        return;
      }
      const path = `admin/tenants/${tenant.id}/credentials/${credential.id}/copy`;
      await copyCredential(client, path);
      setMessage('Clave copiada al portapapeles.');
    });

  return {
    client,
    identity,
    ready,
    loadingView,
    detailFailed,
    loadApp,
    busy,
    message,
    page,
    tenant,
    credentials,
    login,
    select: (id: string) => navigate(appPath(id)),
    execute,
    copy,
    back: () => navigate(adminPaths.apps),
    filters,
    search: (criteria: AppFilters, number = 1) =>
      run(async () => {
        if (identity) {
          setFilters(criteria);
          await load(identity, criteria, number, false);
        }
      }),
    logout: () =>
      run(async () => {
        await client.logout();
        ++detailRequest.current;
        setIdentity(null);
        setTenant(null);
        setFilters({ search: '' });
        setCredentials([]);
      }),
    password: (currentPassword: string, newPassword: string) =>
      run(async () => {
        await client.request('admin/password', decodeAcknowledgement, { currentPassword, newPassword });
        setIdentity(null);
        setMessage('Contraseña actualizada. Inicia sesión de nuevo.');
      }),
  };
}

export type AdminModel = ReturnType<typeof useAdmin>;
