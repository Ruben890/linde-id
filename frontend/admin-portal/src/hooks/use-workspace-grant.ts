import { useEffect, useRef, useState, type FormEvent } from 'react';
import type { useWorkspace } from './use-workspace.js';

export enum GrantStep {
  Person = 'Usuario y rol',
  Scope = 'App y entorno',
  Review = 'Confirmación',
}

export const grantSteps = Object.values(GrantStep);

export function useWorkspaceGrant(model: ReturnType<typeof useWorkspace>) {
  const [step, setStep] = useState(GrantStep.Person);
  const [userId, setUserId] = useState('');
  const [roleId, setRoleId] = useState('');
  const [appId, setAppId] = useState('');
  const [environmentId, setEnvironmentId] = useState('');
  const heading = useRef<HTMLHeadingElement>(null);
  const user = model.management?.users.find((entry) => entry.id === userId);
  const role = model.management?.roles.find((entry) => entry.id === roleId);
  const app = model.apps.find((entry) => entry.appId === appId);
  const environments = model.scopes.filter((entry) => entry.appId === appId);
  const environment = environments.find((entry) => entry.id === environmentId);
  const canContinue = step === GrantStep.Person ? Boolean(user && role) : Boolean(app && environment);

  useEffect(() => heading.current?.focus(), [step]);

  function selectApp(id: string) {
    setAppId(id);
    const preferred = model.scopes.find(
      (entry) => entry.appId === id && entry.environment === role?.defaultEnvironment,
    );
    setEnvironmentId(preferred?.id ?? '');
  }

  function selectRole(id: string) {
    setRoleId(id);
    setAppId('');
    setEnvironmentId('');
  }

  function back() {
    setStep(step === GrantStep.Review ? GrantStep.Scope : GrantStep.Person);
  }

  async function submit(event: FormEvent<HTMLFormElement>, close: () => void) {
    event.preventDefault();
    if (!canContinue || model.busy) return;
    if (step === GrantStep.Person) {
      setStep(GrantStep.Scope);
    } else if (step === GrantStep.Scope) {
      setStep(GrantStep.Review);
    } else if (await model.grant({ userId, roleId, appId, environmentId })) {
      close();
    }
  }

  return {
    step,
    heading,
    userId,
    roleId,
    appId,
    environmentId,
    user,
    role,
    app,
    environments,
    environment,
    canContinue,
    setUserId,
    selectRole,
    selectApp,
    setEnvironmentId,
    back,
    submit,
  };
}
