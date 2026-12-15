import { DeploymentEnvironment } from '../contracts.js';

export interface AppFilters {
  search: string;
  environment?: DeploymentEnvironment;
}

export const deploymentEnvironmentLabels: Record<DeploymentEnvironment, string> = {
  [DeploymentEnvironment.Development]: 'DEV',
  [DeploymentEnvironment.QA]: 'QA',
  [DeploymentEnvironment.Production]: 'PROD',
};

export function parseEnvironment(value: string): DeploymentEnvironment | undefined {
  return Object.values(DeploymentEnvironment).find((environment) => environment === value);
}
