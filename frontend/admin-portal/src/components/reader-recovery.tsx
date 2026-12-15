import { LoadingRegion } from './loading/loading-region.js';
import { useId, type JSX } from 'react';
import type { AdminModel } from '../hooks/use-admin.js';
import { useReaderRecovery } from '../hooks/use-reader-recovery.js';
import { Field } from './field.js';

export function ReaderRecovery({ model }: { model: AdminModel }): JSX.Element {
  const recovery = useReaderRecovery(model);
  const id = useId();
  if (recovery.loading) {
    return (
      <LoadingRegion label="Cargando cuentas de organización">
        <div className="card border border-base-300 p-6 max-w-xl space-y-4">
          <div className="skeleton motion-reduce:animate-none h-7 w-64 max-w-full" />
          <div className="skeleton motion-reduce:animate-none h-12 w-full" />
          <div className="skeleton motion-reduce:animate-none h-20 w-full" />
          <div className="skeleton motion-reduce:animate-none h-12 w-full" />
        </div>
      </LoadingRegion>
    );
  }
  if (recovery.error) {
    return <p role="alert">{recovery.error}</p>;
  }
  return (
    <form {...recovery.form} className="card p-6 bg-base-100 border border-base-300 grid gap-4 max-w-xl">
      <h2 className="text-xl font-semibold">Restablecer acceso de organización</h2>
      <label htmlFor={id}>Cuenta de solo lectura</label>
      <select id={id} name="account" className="select w-full" required defaultValue="">
        <option value="" disabled>
          Selecciona una cuenta
        </option>
        {recovery.readers.map((reader) => (
          <option key={reader.id} value={reader.id}>
            {reader.username}
          </option>
        ))}
      </select>
      <Field
        name="password"
        label="Nueva contraseña de organización"
        help="Cierra las sesiones anteriores de esta cuenta. Comunica la nueva contraseña por un canal seguro."
        type="password"
        autoComplete="new-password"
        minLength={12}
        maxLength={128}
        required
      />
      <button className="btn btn-outline" disabled={model.busy || recovery.readers.length === 0}>
        Restablecer contraseña
      </button>
    </form>
  );
}
