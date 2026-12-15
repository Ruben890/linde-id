import { Action, type Credential } from '../models/contracts.js';
import type { AdminModel } from './use-admin.js';

function credentialStatus(credential: Credential): string {
  if (credential.revoked) {
    return 'Revocada';
  }
  if (new Date(credential.expiresAt).getTime() <= Date.now()) {
    return 'Expirada';
  }
  if (credential.canCopy) {
    return 'Disponible';
  }
  return 'Sin copia disponible';
}

export function useCredentialRow(model: AdminModel, credential: Credential) {
  const execute = (action: Action): void => {
    void model.execute(
      { action, tenantId: model.tenant!.id, credentialId: credential.id },
      crypto.randomUUID(),
    );
  };

  return {
    status: credentialStatus(credential),
    expiration: new Date(credential.expiresAt).toLocaleString(),
    copy: () => {
      void model.copy(credential);
    },
    rotate: () => execute(Action.RotateKey),
    revoke: () => execute(Action.RevokeKey),
  };
}
