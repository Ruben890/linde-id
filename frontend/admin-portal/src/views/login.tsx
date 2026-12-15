import type { JSX } from 'react';
import type { AdminModel } from '../hooks/use-admin.js';
import { useForm, text } from '../hooks/use-form.js';
import { Field } from '../components/field.js';

export function Login({ model }: { model: AdminModel }): JSX.Element {
  const form = useForm(async (data) => model.login(text(data, 'username'), text(data, 'password')));
  return (
    <main className="min-h-screen grid place-items-center p-6 bg-base-200">
      <section className="card bg-base-100 shadow-sm w-full max-w-md p-8 space-y-6">
        <p className="text-primary font-semibold">Linde ID</p>
        <h1 className="text-3xl font-semibold">Accede a tu espacio</h1>
        <p>Acceso de administración.</p>
        <form {...form} className="grid gap-5">
          <Field name="username" label="Usuario" autoComplete="username" required maxLength={100} />
          <Field
            name="password"
            label="Contraseña"
            type="password"
            autoComplete="current-password"
            required
            maxLength={128}
          />
          <button className="btn btn-primary" disabled={model.busy}>
            Iniciar sesión
          </button>
        </form>
        <p role="status">{model.message}</p>
      </section>
    </main>
  );
}
