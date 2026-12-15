import { execFileSync } from 'node:child_process';
import { appendFileSync, readFileSync } from 'node:fs';

const manifests = {
  scanner: 'sdk/scanner/web/package.json',
  core: 'sdk/scanner/core/Cargo.toml',
  connector: 'sdk/connector/Connector/Connector.csproj',
  contracts: 'contracts/Connector.Contracts/Connector.Contracts.csproj',
};

const versionPattern = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$/;
const projectVersion = /<Version>\s*([^<>\s]+)\s*<\/Version>/;

function readVersions(revision) {
  const read = (path) =>
    revision
      ? execFileSync('git', ['show', `${revision}:${path}`], { encoding: 'utf8' })
      : readFileSync(path, 'utf8');

  const versions = {
    scanner: JSON.parse(read(manifests.scanner)).version,
    core: read(manifests.core).match(/^version\s*=\s*"([^"]+)"$/m)?.[1],
    connector: read(manifests.connector).match(projectVersion)?.[1],
    contracts: read(manifests.contracts).match(projectVersion)?.[1],
  };

  for (const [key, version] of Object.entries(versions)) {
    if (typeof version !== 'string' || !versionPattern.test(version)) {
      throw new Error(`Invalid SDK version in ${manifests[key]}.`);
    }
  }
  if (versions.connector !== versions.contracts) {
    throw new Error('Connector and Connector.Contracts must use the same version.');
  }
  return versions;
}

const targets = Object.freeze({ verify: 'verify', both: 'both', connector: 'connector', scanner: 'scanner' });
const current = readVersions();
const target = process.env.RELEASE_TARGET;
const before = process.env.PREVIOUS_COMMIT;
let scanner;
let connector;

if (target) {
  if (!Object.values(targets).includes(target)) throw new Error('Unknown release target.');
  scanner = target !== targets.connector;
  connector = target !== targets.scanner;
} else {
  if (!/^[a-f0-9]{40}$/.test(before) || /^0+$/.test(before)) throw new Error('Invalid previous commit.');
  const previous = readVersions(before);
  scanner = current.scanner !== previous.scanner;
  connector = current.connector !== previous.connector;
  if (current.core !== previous.core && !scanner) {
    throw new Error('A new Core WASM version also requires a Scanner Web version bump.');
  }
  for (const key of Object.keys(current)) {
    const from = previous[key].split('-')[0];
    const to = current[key].split('-')[0];
    const rollback = from === to && !previous[key].includes('-') && current[key].includes('-');
    if (rollback || to.localeCompare(from, 'en', { numeric: true }) < 0) {
      throw new Error(`Cannot downgrade ${key} from ${previous[key]} to ${current[key]}.`);
    }
  }
}

function untagged(selected, tag) {
  if (!selected || target === targets.verify) return selected;
  if (!execFileSync('git', ['tag', '--list', tag], { encoding: 'utf8' }).trim()) return true;
  console.log(`Skipping existing tag ${tag}.`);
  return false;
}

const outputs = {
  scanner: untagged(scanner, `scanner-web-v${current.scanner}`),
  connector: untagged(connector, `connector-v${current.connector}`),
  scanner_version: current.scanner,
  connector_version: current.connector,
};
appendFileSync(
  process.env.GITHUB_OUTPUT,
  Object.entries(outputs)
    .map(([key, value]) => `${key}=${value}\n`)
    .join(''),
);
