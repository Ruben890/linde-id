import type { JSX } from 'react';
import type { AdminModel } from '../../hooks/use-admin.js';
import { useTenantDetail } from '../../hooks/use-tenant-detail.js';
import { Field } from '../../components/field.js';

export function TenantOverview({ model }: { model: AdminModel }): JSX.Element {
  const detail = useTenantDetail(model);
  return (
    <div className="grid max-w-2xl gap-6">
      <section className="card bg-base-100 border border-base-300 p-6 sm:p-8 space-y-6">
        <div>
          <h2 className="text-xl font-semibold">Configuración de sesiones</h2>
        </div>
        <form {...detail.policy} className="grid gap-4">
          <Field
            name="minutes"
            label="Duración de la sesión (minutos)"
            help="Tiempo disponible para completar una verificación en este entorno. Puedes elegir entre 1 y 1440 minutos. Los cambios se aplican a las nuevas verificaciones."
            type="number"
            inputMode="numeric"
            min={1}
            max={1440}
            defaultValue={detail.tenant.sessionMinutes}
            required
          />
          <button className="btn btn-primary justify-self-start" disabled={model.busy}>
            Guardar duración
          </button>
        </form>
        {detail.tenant.website && (
          <dl className="border-t border-base-300 pt-5 text-sm break-words">
            <dt className="font-medium">Página web de la App</dt>
            <dd>{detail.tenant.website}</dd>
          </dl>
        )}
        <div className="border-t border-base-300 pt-5 space-y-3">
          <p className="text-sm">Suspender este entorno bloquea el uso de sus credenciales.</p>
          <button
            type="button"
            className="btn btn-outline"
            disabled={model.busy}
            onClick={detail.changeStatus}
          >
            {detail.statusAction}
          </button>
        </div>
      </section>
    </div>
  );
}
