import { useState } from 'react';
import type { useWorkspace } from '../hooks/use-workspace.js';
import { DeploymentEnvironment } from '../models/contracts.js';
import { workspaceActions, WorkspaceSection } from '../models/workspace.js';
import { ModalDialog } from '../components/modal-dialog.js';
import { WorkspaceGrant } from './workspace-grant.js';

const environments = Object.values(DeploymentEnvironment);

export function WorkspaceManagement({ model }: { model: ReturnType<typeof useWorkspace> }) {
  const { management } = model;
  const [editing, setEditing] = useState(false);
  if (!management) return null;

  const close = () => setEditing(false);

  return (
    <section className="grid gap-5 rounded-2xl border border-base-300 bg-base-100 p-5 sm:p-7">
      {model.section === WorkspaceSection.Roles && (
        <>
          <h2 className="text-xl font-semibold">Roles disponibles</h2>
          <ul className="divide-y divide-base-300 rounded-xl border border-base-300">
            {management.roles.map((role) => (
              <li key={role.id} className="flex flex-wrap items-baseline justify-between gap-2 px-4 py-3">
                <strong>{role.name}</strong>
                <span className="text-sm text-base-content/70">
                  {role.defaultEnvironment ?? 'Entorno por asignación'}
                </span>
              </li>
            ))}
          </ul>
          <button
            type="button"
            className="btn btn-primary justify-self-start"
            onClick={() => setEditing(true)}
          >
            Nuevo rol
          </button>
          {editing && (
            <ModalDialog title="Nuevo rol" busy={model.busy} onDismiss={close}>
              <form
                className="grid gap-3"
                aria-labelledby="workspace-role-form"
                onSubmit={(event) =>
                  void model.createRole(event).then((saved) => {
                    if (saved) close();
                  })
                }
              >
                <h2 id="workspace-role-form" className="text-lg font-semibold">
                  Crear rol
                </h2>
                <label className="block" htmlFor="workspace-role-name">
                  Nombre del rol
                </label>
                <input
                  className="input w-full"
                  id="workspace-role-name"
                  name="name"
                  required
                  maxLength={80}
                />
                <label className="block" htmlFor="workspace-role-default">
                  Entorno predeterminado
                </label>
                <select className="select w-full" id="workspace-role-default" name="defaultEnvironment">
                  <option value="">Elegir en cada asignación</option>
                  {environments.map((item) => (
                    <option key={item}>{item}</option>
                  ))}
                </select>
                <fieldset className="space-y-2">
                  <legend>Acciones permitidas</legend>
                  {workspaceActions.map(({ permission, label }) => (
                    <div className="flex items-center gap-2" key={permission}>
                      <input
                        className="checkbox"
                        type="checkbox"
                        id={`workspace-action-${permission}`}
                        name="permissions"
                        value={permission}
                      />
                      <label htmlFor={`workspace-action-${permission}`}>{label}</label>
                    </div>
                  ))}
                </fieldset>
                <button className="btn btn-primary block" type="submit" disabled={model.busy}>
                  Crear rol
                </button>
                <button
                  type="button"
                  className="btn btn-ghost justify-self-start"
                  onClick={close}
                  disabled={model.busy}
                >
                  Cancelar
                </button>
                <p role="status" className="text-sm empty:hidden">
                  {model.message}
                </p>
              </form>
            </ModalDialog>
          )}
        </>
      )}
      {model.section === WorkspaceSection.Users && (
        <>
          <h2 className="text-xl font-semibold">Usuarios del panel</h2>
          {management.users.length === 0 && (
            <p className="text-sm text-base-content/70">Aún no hay usuarios gestionados.</p>
          )}
          <ul className="divide-y divide-base-300">
            {management.users.map((user) => (
              <li className="py-2 font-medium break-words" key={user.id}>
                {user.username}
              </li>
            ))}
          </ul>
          <button
            type="button"
            className="btn btn-primary justify-self-start"
            onClick={() => setEditing(true)}
          >
            Nuevo usuario
          </button>
          {editing && (
            <ModalDialog title="Nuevo usuario" busy={model.busy} onDismiss={close}>
              <form
                className="grid gap-3"
                aria-labelledby="workspace-user-form"
                onSubmit={(event) =>
                  void model.createUser(event).then((saved) => {
                    if (saved) close();
                  })
                }
              >
                <h2 id="workspace-user-form" className="text-lg font-semibold">
                  Crear usuario
                </h2>
                <label className="block" htmlFor="workspace-username">
                  Usuario
                </label>
                <input
                  className="input w-full"
                  id="workspace-username"
                  name="username"
                  autoComplete="off"
                  required
                  maxLength={100}
                />
                <label className="block" htmlFor="workspace-password">
                  Contraseña inicial (mínimo 12 caracteres)
                </label>
                <input
                  className="input w-full"
                  id="workspace-password"
                  name="password"
                  type="password"
                  autoComplete="new-password"
                  minLength={12}
                  maxLength={128}
                  required
                />
                <button className="btn btn-primary block" type="submit" disabled={model.busy}>
                  Crear usuario
                </button>
                <button
                  type="button"
                  className="btn btn-ghost justify-self-start"
                  onClick={close}
                  disabled={model.busy}
                >
                  Cancelar
                </button>
                <p role="status" className="text-sm empty:hidden">
                  {model.message}
                </p>
              </form>
            </ModalDialog>
          )}
        </>
      )}
      {model.section === WorkspaceSection.Access && (
        <>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="text-xl font-semibold">Accesos asignados</h2>
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setEditing(true)}
              disabled={!management.roles.length || !model.apps.length || !management.users.length}
            >
              Asignar acceso
            </button>
          </div>
          {editing && (
            <ModalDialog title="Asignar acceso" busy={model.busy} onDismiss={close}>
              <WorkspaceGrant model={model} close={close} />
              <p role="status" className="mt-2 text-sm empty:hidden">
                {model.message}
              </p>
            </ModalDialog>
          )}
          {!management.users.length && (
            <div className="rounded-xl bg-base-200 p-4 text-sm">
              Crea un usuario para poder asignarle acceso.
              <button
                type="button"
                className="btn btn-ghost btn-sm ml-2"
                onClick={() => model.setSection(WorkspaceSection.Users)}
              >
                Ir a usuarios
              </button>
            </div>
          )}
          {management.users.length > 0 && !model.grants.length && (
            <p className="text-sm text-base-content/70">Aún no hay accesos asignados.</p>
          )}
          <ul className="divide-y divide-base-300">
            {model.grants.map((grant) => (
              <li
                key={`${grant.userId}/${grant.environmentId}`}
                className="flex flex-wrap items-center justify-between gap-3 py-3"
              >
                <span className="min-w-0 break-words">{grant.label}</span>
                <button
                  type="button"
                  className="btn btn-outline btn-sm"
                  disabled={model.busy}
                  onClick={() => void model.revoke(grant.userId, grant.environmentId)}
                >
                  Revocar acceso
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
      {model.section === WorkspaceSection.Environments && (
        <>
          <h2 className="text-xl font-semibold">Entornos habilitados</h2>
          {model.scopes.length === 0 && (
            <p className="text-sm text-base-content/70">Crea una App antes de habilitar un entorno.</p>
          )}
          <ul className="divide-y divide-base-300">
            {model.scopes.map((scope) => (
              <li key={scope.id} className="flex flex-wrap items-center justify-between gap-2 py-2">
                <span className="min-w-0 break-words">{scope.name}</span>
                <span className="badge badge-outline">{scope.environment}</span>
              </li>
            ))}
          </ul>
          {model.apps.length > 0 && (
            <>
              <button
                type="button"
                className="btn btn-primary justify-self-start"
                onClick={() => setEditing(true)}
              >
                Habilitar un entorno
              </button>
              {editing && (
                <ModalDialog title="Habilitar un entorno" busy={model.busy} onDismiss={close}>
                  <form
                    className="grid gap-3"
                    aria-labelledby="workspace-environment-form"
                    onSubmit={(event) =>
                      void model.createEnvironment(event).then((saved) => {
                        if (saved) close();
                      })
                    }
                  >
                    <h2 id="workspace-environment-form" className="text-lg font-semibold">
                      Habilitar entorno
                    </h2>
                    <label className="block" htmlFor="workspace-app">
                      App
                    </label>
                    <select className="select w-full" id="workspace-app" name="appId" required>
                      {model.apps.map((app) => (
                        <option key={app.appId} value={app.appId}>
                          {app.name}
                        </option>
                      ))}
                    </select>
                    <label className="block" htmlFor="workspace-new-environment">
                      Entorno
                    </label>
                    <select
                      className="select w-full"
                      id="workspace-new-environment"
                      name="environment"
                      required
                    >
                      {environments.map((item) => (
                        <option key={item}>{item}</option>
                      ))}
                    </select>
                    <button className="btn btn-primary block" type="submit" disabled={model.busy}>
                      Habilitar entorno
                    </button>
                    <button
                      type="button"
                      className="btn btn-ghost justify-self-start"
                      onClick={close}
                      disabled={model.busy}
                    >
                      Cancelar
                    </button>
                    <p role="status" className="text-sm empty:hidden">
                      {model.message}
                    </p>
                  </form>
                </ModalDialog>
              )}
            </>
          )}
        </>
      )}
    </section>
  );
}
