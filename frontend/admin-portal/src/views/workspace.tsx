import { Key, LockKey, Stack, Users, SquaresFour } from '@phosphor-icons/react';
import type { AdminClient } from '../api/admin-client.js';
import { useWorkspace } from '../hooks/use-workspace.js';
import { deploymentEnvironmentLabels } from '../models/companies/app-filters.js';
import { WorkspaceSection } from '../models/workspace.js';
import { WorkspaceManagement } from './workspace-management.js';
import { WorkspaceVariables } from './workspace-variables.js';

const sections = [
  { section: WorkspaceSection.Variables, Icon: Key },
  { section: WorkspaceSection.Access, Icon: LockKey },
  { section: WorkspaceSection.Users, Icon: Users },
  { section: WorkspaceSection.Roles, Icon: Stack },
  { section: WorkspaceSection.Environments, Icon: SquaresFour },
];

export function Workspace({ client, administrator }: { client: AdminClient; administrator: boolean }) {
  const model = useWorkspace(client, administrator);
  const isVariables = model.section === WorkspaceSection.Variables;
  return (
    <section className="mx-auto grid max-w-5xl gap-5" aria-labelledby="workspace-title">
      <header className="pb-1">
        <h1 id="workspace-title" className="text-3xl font-semibold tracking-tight sm:text-4xl">
          Accesos y variables
        </h1>
        <p className="mt-2 text-sm text-base-content/70">
          Gestiona permisos y variables para cada entorno de tus Apps.
        </p>
      </header>
      {administrator && (
        <nav
          aria-label="Secciones de accesos y variables"
          className="flex flex-wrap gap-1 rounded-2xl border border-base-300 bg-base-100 p-1.5 sm:gap-2"
        >
          {sections.map(({ section, Icon }) => (
            <button
              key={section}
              type="button"
              aria-pressed={model.section === section}
              onClick={() => model.setSection(section)}
              className="btn btn-ghost btn-sm min-h-9 gap-2 rounded-xl aria-pressed:bg-primary/10 aria-pressed:text-primary aria-pressed:font-semibold"
            >
              <Icon size={17} aria-hidden="true" /> {section}
            </button>
          ))}
        </nav>
      )}
      {isVariables && (
        <div className="grid min-w-0 gap-5 rounded-2xl border border-base-300 bg-base-100 p-5 sm:p-7">
          {model.active && (
            <>
              <div className="grid max-w-2xl min-w-0 gap-1.5 border-b border-base-300 pb-5">
                <label htmlFor="workspace-environment" className="text-sm font-medium">
                  App y entorno
                </label>
                <select
                  className="select w-full min-w-0"
                  id="workspace-environment"
                  value={model.active.id}
                  onChange={(event) => model.setSelection(event.target.value)}
                >
                  {model.scopes.map((scope) => (
                    <option key={scope.id} value={scope.id}>
                      {deploymentEnvironmentLabels[scope.environment]} · {scope.name}
                    </option>
                  ))}
                </select>
                <p className="break-words text-xs text-base-content/70">{model.active.name}</p>
              </div>
              <WorkspaceVariables key={model.active.id} environmentId={model.active.id} client={client} />
            </>
          )}
          {model.workspace && !model.active && (
            <p className="text-sm text-base-content/70">Aún no tienes entornos asignados.</p>
          )}
          {!model.workspace && !model.message && <p role="status">Cargando entornos…</p>}
        </div>
      )}
      {administrator && !isVariables && <WorkspaceManagement key={model.section} model={model} />}
      <p role="status" className="text-sm text-base-content/75 empty:hidden">
        {model.message}
      </p>
    </section>
  );
}
