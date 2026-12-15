import { spawnSync } from 'node:child_process';
import { loadLocalEnv } from './configuration/load-local-env.mjs';

const argument = process.argv[2];
const packaging = argument === '--package';
const coreArtifact = packaging ? undefined : argument;
if (packaging) process.env.SCANNER_PUBLIC_API_BASE_URL = '';
loadLocalEnv('sdk/scanner/web/.env');

function run(script, args = []) {
  const result = spawnSync(process.execPath, [`scripts/build/${script}`, ...args], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}

if (!coreArtifact) run('build-scanner-core.mjs');
run('build-scanner-web.mjs', coreArtifact ? [coreArtifact] : []);
