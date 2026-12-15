import { loadEnvFile } from 'node:process';

export function loadLocalEnv(path) {
  try {
    loadEnvFile(path);
  } catch (error) {
    if (error.code !== 'ENOENT') {
      throw error;
    }
  }
}
