import { execFileSync } from 'node:child_process';
import { copyFileSync, cpSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const directory = 'sdk/scanner/web';
const source = JSON.parse(readFileSync(`${directory}/package.json`, 'utf8'));
const build = JSON.parse(readFileSync(`${directory}/dist/scanner-manifest.json`, 'utf8'));
if (source.name !== '@linde-id/scanner-web' || source.version !== build.webVersion) {
  throw new Error('Unexpected Scanner Web name or build version.');
}

const repository = 'https://github.com/Ruben890/linde-id';
const manifest = {
  name: source.name,
  version: source.version,
  description:
    'SDK web para capturar cédulas y pasaportes, evaluar la calidad de imagen con WebAssembly e integrar la prueba de vida de Linde ID.',
  keywords: [
    'linde-id',
    'identity-verification',
    'document-scanner',
    'liveness',
    'webassembly',
    'typescript',
  ],
  author: 'Linde ID',
  license: 'MIT',
  homepage: 'https://ruben890.github.io/linde-id/',
  repository: { type: 'git', url: `git+${repository}.git`, directory },
  bugs: { url: `${repository}/issues` },
  publishConfig: { access: 'public', registry: 'https://registry.npmjs.org/' },
  type: source.type,
  main: source.exports['.'].import,
  types: source.exports['.'].types,
  files: ['dist'],
  exports: source.exports,
  dependencies: source.dependencies,
  peerDependencies: source.peerDependencies,
  peerDependenciesMeta: source.peerDependenciesMeta,
};

const stage = mkdtempSync(join(tmpdir(), 'scanner-web-'));
cpSync(`${directory}/dist`, join(stage, 'dist'), { recursive: true });
copyFileSync('LICENSE', join(stage, 'LICENSE'));
copyFileSync('.github/packaging/scanner-web.md.in', join(stage, 'README.md'));
writeFileSync(join(stage, 'package.json'), JSON.stringify(manifest, null, 2) + '\n');
mkdirSync('artifacts/npm', { recursive: true });
execFileSync('npm', ['pack', stage, '--ignore-scripts', '--pack-destination', 'artifacts/npm', '--silent'], {
  stdio: 'inherit',
});
