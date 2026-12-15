import { GrantStep, grantSteps, useWorkspaceGrant } from '../hooks/use-workspace-grant.js';
import type { useWorkspace } from '../hooks/use-workspace.js';
import { deploymentEnvironmentLabels } from '../models/companies/app-filters.js';

export function WorkspaceGrant({
  model,
  close,
}: {
  model: ReturnType<typeof useWorkspace>;
  close: () => void;
}) {
  const form = useWorkspaceGrant(model);
  return (
    <form
      onSubmit={(event) => void form.submit(event, close)}
      aria-labelledby="workspace-grant-title"
      className="grid gap-6"
    >
      <div>
        <h2 id="workspace-grant-title" className="text-xl font-semibold">
          Asignar acceso
        </h2>
        <p className="mt-1 text-sm text-base-content/70">
          Elige quién puede trabajar en un entorno de la App.
        </p>
      </div>
      <ol className="steps w-full text-xs sm:text-sm" aria-label="Pasos para asignar acceso">
        {grantSteps.map((step, index) => (
          <li
            key={step}
            className={index <= grantSteps.indexOf(form.step) ? 'step step-primary' : 'step'}
            aria-current={step === form.step ? 'step' : undefined}
          >
            {step}
          </li>
        ))}
      </ol>
      <h3 className="font-semibold" tabIndex={-1} ref={form.heading}>
        {form.step}
      </h3>
      {form.step === GrantStep.Person && (
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="grid min-w-0 gap-1.5">
            Usuario
            <select
              className="select w-full"
              required
              value={form.userId}
              onChange={(event) => form.setUserId(event.target.value)}
            >
              <option value="">Selecciona un usuario</option>
              {model.management?.users.map((user) => (
                <option key={user.id} value={user.id}>
                  {user.username}
                </option>
              ))}
            </select>
          </label>
          <label className="grid min-w-0 gap-1.5">
            Rol
            <select
              className="select w-full"
              required
              value={form.roleId}
              onChange={(event) => form.selectRole(event.target.value)}
            >
              <option value="">Selecciona un rol</option>
              {model.management?.roles.map((role) => (
                <option key={role.id} value={role.id}>
                  {role.name}
                </option>
              ))}
            </select>
          </label>
        </div>
      )}
      {form.step === GrantStep.Scope && (
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="grid min-w-0 gap-1.5">
            App
            <select
              className="select w-full"
              required
              value={form.appId}
              onChange={(event) => form.selectApp(event.target.value)}
            >
              <option value="">Selecciona una App</option>
              {model.apps.map((app) => (
                <option key={app.appId} value={app.appId}>
                  {app.name}
                </option>
              ))}
            </select>
          </label>
          <label className="grid min-w-0 gap-1.5">
            Entorno
            <select
              className="select w-full"
              required
              disabled={!form.appId}
              value={form.environmentId}
              onChange={(event) => form.setEnvironmentId(event.target.value)}
            >
              <option value="">Selecciona un entorno</option>
              {form.environments.map((scope) => (
                <option key={scope.id} value={scope.id}>
                  {deploymentEnvironmentLabels[scope.environment]}
                </option>
              ))}
            </select>
          </label>
        </div>
      )}
      {form.step === GrantStep.Review && (
        <dl className="grid grid-cols-[auto_1fr] gap-x-5 gap-y-3 rounded-xl bg-base-200 p-4 text-sm">
          <dt>Usuario</dt>
          <dd className="break-words font-medium">{form.user?.username}</dd>
          <dt>Rol</dt>
          <dd className="break-words font-medium">{form.role?.name}</dd>
          <dt>App</dt>
          <dd className="break-words font-medium">{form.app?.name}</dd>
          <dt>Entorno</dt>
          <dd className="font-medium">
            {form.environment && deploymentEnvironmentLabels[form.environment.environment]}
          </dd>
        </dl>
      )}
      <div className="flex flex-wrap gap-2 border-t border-base-300 pt-4">
        {form.step !== GrantStep.Person && (
          <button type="button" className="btn btn-outline" disabled={model.busy} onClick={form.back}>
            Anterior
          </button>
        )}
        <button type="submit" className="btn btn-primary" disabled={!form.canContinue || model.busy}>
          {form.step === GrantStep.Review ? 'Confirmar acceso' : 'Continuar'}
        </button>
        <button type="button" className="btn btn-ghost" disabled={model.busy} onClick={close}>
          Cancelar
        </button>
      </div>
    </form>
  );
}
