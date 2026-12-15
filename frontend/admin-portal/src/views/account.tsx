import type { JSX } from 'react';
import type { AdminClient } from '../api/admin-client.js';
import { Role } from '../models/contracts.js';
import { useInstallationProfile } from '../hooks/use-installation-profile.js';
import type { AdminModel } from '../hooks/use-admin.js';
import { useForm, text } from '../hooks/use-form.js';
import { Field } from '../components/field.js';

export function Account({ model, client }: { model: AdminModel; client: AdminClient }): JSX.Element {
  const form = useForm(async (data) => model.password(text(data, 'current'), text(data, 'password')));
  const administrator = model.identity?.role === Role.Administrator;
  const { profile, failed } = useInstallationProfile(client, administrator);
  return (
    <section className="max-w-xl space-y-6">
      <h1 className="text-3xl font-semibold">Tu cuenta</h1>
      {administrator && (
        <section className="rounded-2xl border border-base-300 bg-base-100 p-5 space-y-3">
          <h2 className="text-xl font-semibold">Organización de esta instalación</h2>
          {profile && (
            <dl className="grid gap-2 break-words">
              <dt className="font-medium">Nombre de la organización</dt>
              <dd>{profile.name}</dd>
              <dt className="font-medium">Dirección</dt>
              <dd>{profile.address || 'Sin indicar'}</dd>
              <dt className="font-medium">Página web</dt>
              <dd>{profile.website || 'Sin indicar'}</dd>
            </dl>
          )}
          {failed && <p role="status">No pudimos cargar los datos de la instalación.</p>}
          {!profile && !failed && <p role="status">Cargando datos de la instalación…</p>}
        </section>
      )}
      <h2 className="text-xl font-semibold">Cambiar contraseña</h2>
      <p>El cambio de contraseña cierra tus sesiones anteriores.</p>
      <form {...form} className="grid gap-5">
        <Field
          name="current"
          label="Contraseña actual"
          type="password"
          autoComplete="current-password"
          required
          maxLength={128}
        />
        <Field
          name="password"
          label="Nueva contraseña"
          help="Debe tener entre 12 y 128 caracteres y ser distinta de la actual."
          type="password"
          autoComplete="new-password"
          required
          minLength={12}
          maxLength={128}
        />
        <button className="btn btn-primary" disabled={model.busy}>
          Cambiar contraseña
        </button>
      </form>
    </section>
  );
}
