import { readFile } from 'node:fs/promises';

const web = JSON.parse(await readFile('sdk/scanner/web/package.json', 'utf8'));
const core =
  process.argv[2] ??
  (await readFile('sdk/scanner/core/Cargo.toml', 'utf8')).match(/^version = "([^"]+)"$/m)?.[1];
const source = await readFile('sdk/scanner/web/src/configuration/scanner-version.ts', 'utf8');
const declaredWeb = source.match(/SCANNER_WEB_VERSION = '([^']+)'/)?.[1];
const declaredCore = source.match(/SCANNER_CORE_VERSION = '([^']+)'/)?.[1];
const semver = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?$/;
if (
  !core ||
  !semver.test(core) ||
  !semver.test(web.version) ||
  web.version !== declaredWeb ||
  core !== declaredCore
) {
  throw new Error(
    'Scanner versions must be valid and match the core version, package.json and scanner-version.ts.',
  );
}
console.log(`Scanner Web ${web.version}; compatible Core ${core}.`);
