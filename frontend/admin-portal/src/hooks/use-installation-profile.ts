import { useEffect, useState } from 'react';
import { z } from 'zod/mini';
import type { AdminClient } from '../api/admin-client.js';

import { schemaDecoder } from '../api/decoding/schema-decoder.js';

const installationProfile = z.object({ name: z.string(), address: z.string(), website: z.string() });

const decodeInstallationProfile = schemaDecoder(installationProfile);

export function useInstallationProfile(client: AdminClient, visible: boolean) {
  const [profile, setProfile] = useState<z.infer<typeof installationProfile>>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    if (!visible) return;
    let active = true;
    void client.request('admin/workspace/installation', decodeInstallationProfile).then(
      (result) => {
        if (active) setProfile(result);
      },
      () => {
        if (active) setFailed(true);
      },
    );
    return () => {
      active = false;
    };
  }, [client, visible]);

  return { profile, failed };
}
