import { useState } from 'react';
import { DeploymentEnvironment } from '../models/contracts.js';
import { AccessAction, CompanySection } from '../models/companies/detail.js';

export function useCompanySections() {
  const [section, setSection] = useState(CompanySection.Overview);
  const [environment, setEnvironment] = useState(DeploymentEnvironment.Development);
  const [issuing, setIssuing] = useState(false);
  const [access, setAccess] = useState(AccessAction.List);

  const select = (value: CompanySection): void => {
    setSection(value);
    setIssuing(false);
    setAccess(AccessAction.List);
  };

  return {
    section,
    environment,
    completeIssuing: (value: DeploymentEnvironment) => {
      setEnvironment(value);
      setIssuing(false);
    },
    select,
    issuing,
    startIssuing: () => setIssuing(true),
    closeIssuing: () => setIssuing(false),
    access,
    setAccess,
  };
}
