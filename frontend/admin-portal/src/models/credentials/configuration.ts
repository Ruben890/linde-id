import { DeploymentEnvironment } from '../contracts.js';

export enum CredentialStep {
  Environment = 'environment',
  Validity = 'validity',
  Confirm = 'confirm',
}

export const credentialSteps = [
  { step: CredentialStep.Environment, label: 'Entorno' },
  { step: CredentialStep.Validity, label: 'Vigencia' },
  { step: CredentialStep.Confirm, label: 'Confirmación' },
] as const;

export const environments = [
  { value: DeploymentEnvironment.Development, label: 'DEV', description: 'Integración y desarrollo' },
  { value: DeploymentEnvironment.QA, label: 'QA', description: 'Pruebas y certificación' },
  { value: DeploymentEnvironment.Production, label: 'PROD', description: 'Operación de producción' },
] as const;

export const environmentLabels: Record<DeploymentEnvironment, string> = {
  [DeploymentEnvironment.Development]: 'DEV',
  [DeploymentEnvironment.QA]: 'QA',
  [DeploymentEnvironment.Production]: 'PROD',
};
