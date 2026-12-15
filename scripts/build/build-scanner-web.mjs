import { loadLocalEnv } from './configuration/load-local-env.mjs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { mkdir, copyFile, writeFile, readFile } from 'node:fs/promises';
import { build } from 'esbuild';
import { resolve } from 'node:path';

function run(command, args) {
  const result = spawnSync(command, args, { stdio: 'inherit' });
  if (result.error || result.status !== 0) {
    throw new Error(`Scanner build failed: ${command}`);
  }
}

loadLocalEnv('sdk/scanner/web/.env');
const apiBaseUrl = process.env.SCANNER_PUBLIC_API_BASE_URL ?? '';
if (apiBaseUrl) {
  const url = new URL(apiBaseUrl);
  if (url.username || url.password || url.search || url.hash || !['http:', 'https:'].includes(url.protocol)) {
    throw new Error('SCANNER_PUBLIC_API_BASE_URL must be a public HTTP(S) URL without credentials.');
  }
}

const coreDirectory = resolve(process.argv[2] ?? 'sdk/scanner/core/dist');
const coreManifest = JSON.parse(await readFile(resolve(coreDirectory, 'manifest.json'), 'utf8'));
run(process.execPath, ['scripts/build/check-scanner-versions.mjs', String(coreManifest.version ?? '')]);
await mkdir('sdk/scanner/web/generated', { recursive: true });
for (const asset of ['scanner_core.js', 'scanner_core.d.ts', 'scanner_core_bg.wasm']) {
  await copyFile(resolve(coreDirectory, asset), resolve('sdk/scanner/web/generated', asset));
}
run('node', [
  'node_modules/@tailwindcss/cli/dist/index.mjs',
  '-i',
  'sdk/scanner/web/src/ui/scanner.css',
  '-o',
  'sdk/scanner/web/generated/scanner.css',
  '--minify',
]);
run('node', ['node_modules/typescript/bin/tsc', '-p', 'sdk/scanner/web/tsconfig.json']);
await mkdir('sdk/scanner/web/dist', { recursive: true });
const result = await build({
  entryPoints: {
    scanner: 'sdk/scanner/web/src/index.ts',
    'scanner-ui': 'sdk/scanner/web/src/ui/scanner-element.tsx',
    'scanner-worker': 'sdk/scanner/web/src/core/scanner-worker.ts',
  },
  outdir: 'sdk/scanner/web/dist',
  define: { __SCANNER_API_BASE_URL__: JSON.stringify(apiBaseUrl) },
  bundle: true,
  format: 'esm',
  platform: 'browser',
  target: ['es2022'],
  loader: { '.css': 'text' },
  minify: true,
  sourcemap: false,
  metafile: true,
});
// Keep React shared with the consuming application for the standalone panel.
await build({
  entryPoints: {
    'scanner-liveness': 'sdk/scanner/web/src/ui/liveness/liveness-panel.tsx',
  },
  outdir: 'sdk/scanner/web/dist',
  jsx: 'automatic',
  bundle: true,
  external: ['react'],
  format: 'esm',
  platform: 'browser',
  target: ['es2022'],
  minify: true,
});
await copyFile('sdk/scanner/web/src/ui/liveness/liveness.css', 'sdk/scanner/web/dist/scanner-liveness.css');
await copyFile('sdk/scanner/web/generated/scanner_core_bg.wasm', 'sdk/scanner/web/dist/scanner_core_bg.wasm');
await copyFile('sdk/scanner/web/THIRD_PARTY_NOTICES.txt', 'sdk/scanner/web/dist/THIRD_PARTY_NOTICES.txt');
await mkdir('artifacts/scanner', { recursive: true });
await writeFile('artifacts/scanner/esbuild-meta.json', JSON.stringify(result.metafile, null, 2));

const webPackage = JSON.parse(await readFile('sdk/scanner/web/package.json', 'utf8'));
const assets = {};
for (const name of [
  'scanner.js',
  'scanner-ui.js',
  'scanner-worker.js',
  'scanner-liveness.js',
  'scanner-liveness.css',
  'scanner_core_bg.wasm',
]) {
  const bytes = await readFile(`sdk/scanner/web/dist/${name}`);
  assets[name] = { bytes: bytes.length, sha256: createHash('sha256').update(bytes).digest('hex') };
}
await writeFile(
  'sdk/scanner/web/dist/scanner-manifest.json',
  JSON.stringify(
    {
      webVersion: webPackage.version,
      coreVersion: coreManifest.version,
      assets,
    },
    null,
    2,
  ) + '\n',
);
