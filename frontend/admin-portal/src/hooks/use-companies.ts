import { useState } from 'react';
import { deploymentEnvironmentLabels, parseEnvironment } from '../models/companies/app-filters.js';
import { DeploymentEnvironment } from '../models/contracts.js';
import type { AdminModel } from './use-admin.js';
import { text, useForm } from './use-form.js';

export function useCompanies(model: AdminModel) {
  const [creating, setCreating] = useState(false);
  const search = useForm(async (data) => {
    const environment = parseEnvironment(text(data, 'environment'));
    const criteria = { search: text(data, 'search').trim(), ...(environment ? { environment } : {}) };
    await model.search(criteria);
  });

  const groups = Object.values(DeploymentEnvironment)
    .map((environment) => ({
      environment,
      label: deploymentEnvironmentLabels[environment],
      items: model.page.items.filter(
        (row) => (row.environment ?? model.identity?.environment) === environment,
      ),
    }))
    .filter((group) => group.items.length > 0);

  const toggleCreate = (): void => setCreating((value) => !value);

  const cancelCreate = (): void => setCreating(false);

  const previous = (): void => {
    void model.search(model.filters, model.page.page - 1);
  };

  const next = (): void => {
    void model.search(model.filters, model.page.page + 1);
  };

  return { creating, groups, search, toggleCreate, cancelCreate, previous, next };
}
