import { decodeReceipt } from './decoding/company-responses.js';
import { Portal, PortalClient } from './portal-client.js';
import type { Command, Receipt } from '../models/contracts.js';
export { ApiError } from './portal-client.js';

export class AdminClient extends PortalClient {
  constructor(prefix: string) {
    super(prefix, Portal.Admin);
  }

  execute(command: Command, key: string): Promise<Receipt> {
    return this.request('admin/operations', decodeReceipt, command, key);
  }
}
