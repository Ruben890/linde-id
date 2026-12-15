import { Action, Role } from '../models/contracts.js';
import type { AdminModel } from './use-admin.js';
import { text, useForm } from './use-form.js';

export function useTenantDetail(model: AdminModel) {
  const tenant = model.tenant!;
  const admin = model.identity?.role === Role.Administrator;
  const policy = useForm(async (data, key) =>
    model.execute(
      { action: Action.SetSessionLifetime, tenantId: tenant.id, sessionMinutes: Number(data.get('minutes')) },
      key,
    ),
  );
  const reader = useForm(async (data, key) =>
    model.execute(
      {
        action: Action.CreateReader,
        tenantId: tenant.id,
        username: text(data, 'username'),
        password: text(data, 'password'),
      },
      key,
    ),
  );

  const changeStatus = (): void => {
    void model.execute(
      { action: tenant.isEnabled ? Action.SuspendTenant : Action.EnableTenant, tenantId: tenant.id },
      crypto.randomUUID(),
    );
  };

  return {
    tenant,
    admin,
    policy,
    reader,
    changeStatus,
    statusAction: tenant.isEnabled ? 'Suspender entorno' : 'Reactivar entorno',
  };
}
