import { useState } from 'react';
import { DeploymentEnvironment, type Credential } from '../models/contracts.js';

export function useCredentialFilter(credentials: readonly Credential[], initial: DeploymentEnvironment) {
  const [environment, setEnvironment] = useState(initial);
  return {
    environment,
    setEnvironment,
    credentials: credentials.filter((value) => value.environment === environment),
  };
}
