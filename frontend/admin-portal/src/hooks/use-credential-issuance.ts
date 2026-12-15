import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Action, DeploymentEnvironment } from '../models/contracts.js';
import { CredentialStep } from '../models/credentials/configuration.js';
import type { AdminModel } from './use-admin.js';

export function useCredentialIssuance(
  model: AdminModel,
  complete: (environment: DeploymentEnvironment) => void,
) {
  const [step, setStep] = useState(CredentialStep.Environment);
  const [environment, setEnvironment] = useState(DeploymentEnvironment.Development);
  const [days, setDays] = useState(30);
  const heading = useRef<HTMLHeadingElement>(null);
  const key = useRef(crypto.randomUUID());

  useEffect(() => heading.current?.focus(), [step]);

  const submit = async (event: FormEvent<HTMLFormElement>): Promise<void> => {
    event.preventDefault();
    if (model.busy) return;
    if (step === CredentialStep.Environment) {
      setStep(CredentialStep.Validity);
      return;
    }
    if (step === CredentialStep.Validity) {
      setStep(CredentialStep.Confirm);
      return;
    }
    const success = await model.execute(
      { action: Action.IssueApiKey, tenantId: model.tenant!.id, environment, keyDays: days },
      key.current,
    );
    if (success) complete(environment);
  };

  const back = (): void => {
    setStep(step === CredentialStep.Confirm ? CredentialStep.Validity : CredentialStep.Environment);
  };

  const change = (): void => {
    key.current = crypto.randomUUID();
  };

  return { step, environment, days, heading, setEnvironment, setDays, submit, back, change };
}
