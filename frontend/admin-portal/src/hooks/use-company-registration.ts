import { Action } from '../models/contracts.js';
import type { AdminModel } from './use-admin.js';
import { text, useForm } from './use-form.js';

export function useCompanyRegistration(model: AdminModel) {
  return useForm(async (data, key) => {
    if (model.busy) return;
    await model.execute(
      {
        action: Action.CreateTenant,
        name: text(data, 'name').trim(),
        website: text(data, 'website').trim() || null,
        address: null,
        rnc: null,
      },
      key,
    );
  });
}
