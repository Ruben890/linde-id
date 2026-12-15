import type { JSX } from 'react';
import type { AdminModel } from '../../hooks/use-admin.js';
import { useTenantDetail } from '../../hooks/use-tenant-detail.js';
import { AccessAction } from '../../models/companies/detail.js';
import { ReaderRecovery } from '../../components/reader-recovery.js';
import { Field } from '../../components/field.js';

export function TenantAccess({
  model,
  action,
  select,
}: {
  model: AdminModel;
  action: AccessAction;
  select: (action: AccessAction) => void;
}): JSX.Element {
  const detail = useTenantDetail(model);
  return (
    <section className="space-y-6">
      <div>
        <h2 className="text-xl font-semibold">Accesos al portal de la organización</h2>
        <p className="text-sm text-base-content/70 mt-2">
          Los usuarios pueden consultar su organización y copiar sus claves. No pueden modificar datos.
        </p>
      </div>
      <div className="flex flex-wrap gap-3">
        <button
          className={action === AccessAction.Create ? 'btn btn-primary' : 'btn btn-outline'}
          onClick={() => select(AccessAction.Create)}
          aria-pressed={action === AccessAction.Create}
        >
          Crear acceso
        </button>
        <button
          className={action === AccessAction.Reset ? 'btn btn-primary' : 'btn btn-outline'}
          onClick={() => select(AccessAction.Reset)}
          aria-pressed={action === AccessAction.Reset}
        >
          Restablecer contraseña
        </button>
      </div>
      {action === AccessAction.List && (
        <div className="card bg-base-100 border border-base-300 p-8">
          <p>Elige una acción para administrar el acceso de la organización.</p>
        </div>
      )}
      {action === AccessAction.Reset && <ReaderRecovery model={model} />}
      {action === AccessAction.Create && (
        <form
          {...detail.reader}
          className="card p-6 sm:p-8 bg-base-100 border border-base-300 grid gap-5 max-w-xl"
        >
          <h3 className="text-lg font-semibold">Nuevo acceso de solo lectura</h3>
          <Field name="username" label="Usuario del portal" autoComplete="off" required maxLength={100} />
          <Field
            name="password"
            label="Contraseña inicial"
            type="password"
            autoComplete="new-password"
            required
            minLength={12}
            maxLength={128}
          />
          <p className="text-sm text-base-content/70">
            De 12 a 128 caracteres. Comunica la contraseña por un canal seguro.
          </p>
          <button className="btn btn-primary" disabled={model.busy}>
            Crear acceso de solo lectura
          </button>
        </form>
      )}
    </section>
  );
}
