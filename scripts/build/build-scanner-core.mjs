import { spawnSync } from 'node:child_process';
import { access, mkdir, readFile, writeFile } from 'node:fs/promises';
import { constants } from 'node:fs';
import { resolve } from 'node:path';

function run(command, args) {
  const result = spawnSync(command, args, { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) throw new Error(`Scanner Core build failed: ${command}`);
}

const manifest = 'sdk/scanner/core/Cargo.toml';
const output = 'sdk/scanner/core/dist';
const content = await readFile(manifest, 'utf8');
const version = content.match(/^version = "([^"]+)"$/m)?.[1];
if (!version) throw new Error('Scanner Core version is missing.');

const lockfile = await readFile('sdk/scanner/core/Cargo.lock', 'utf8');
const bindgenVersion = lockfile.match(/^name = "wasm-bindgen"\r?\nversion = "([^"]+)"$/m)?.[1];
if (!bindgenVersion) throw new Error('Scanner Core wasm-bindgen version is missing from Cargo.lock.');
const localBindgen = resolve(
  'artifacts/toolchain/bin',
  process.platform === 'win32' ? 'wasm-bindgen.exe' : 'wasm-bindgen',
);
const hasLocalBindgen = await access(localBindgen, constants.X_OK).then(
  () => true,
  () => false,
);
const wasmBindgen = process.env.WASM_BINDGEN_BIN ?? (hasLocalBindgen ? localBindgen : 'wasm-bindgen');
const bindgen = spawnSync(wasmBindgen, ['--version'], { encoding: 'utf8' });
if (bindgen.status !== 0 || bindgen.stdout.trim() !== `wasm-bindgen ${bindgenVersion}`) {
  throw new Error(
    `Scanner Core requires wasm-bindgen ${bindgenVersion}. Install it with cargo +1.100.0 install wasm-bindgen-cli --version ${bindgenVersion} --locked, or set WASM_BINDGEN_BIN to the matching executable.`,
  );
}

await mkdir(output, { recursive: true });
run('cargo', [
  '+1.100.0',
  'build',
  '--manifest-path',
  manifest,
  '--target',
  'wasm32-unknown-unknown',
  '--release',
  '--locked',
]);
run(wasmBindgen, [
  'sdk/scanner/core/target/wasm32-unknown-unknown/release/scanner_core.wasm',
  '--target',
  'web',
  '--out-dir',
  output,
]);
await writeFile(`${output}/manifest.json`, JSON.stringify({ version }, null, 2) + '\n');
