import { fileURLToPath } from 'node:url';
import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

const root = fileURLToPath(new URL('.', import.meta.url));

export default defineConfig(({ mode }) => {
  const environment = loadEnv(mode, root, 'BFF_');
  const host = process.env.BFF_WEB_HOST ?? environment.BFF_WEB_HOST ?? '127.0.0.1';
  const port = Number(process.env.BFF_WEB_PORT ?? environment.BFF_WEB_PORT ?? '5173');
  const target = `http://${process.env.BFF_HOST ?? environment.BFF_HOST ?? '127.0.0.1'}:${process.env.BFF_PORT ?? environment.BFF_PORT ?? '5186'}`;
  const version = process.env.BFF_API_VERSION ?? environment.BFF_API_VERSION ?? 'v1';
  const api = new URL(target);
  if (
    !['127.0.0.1', 'localhost', '[::1]'].includes(host) ||
    !Number.isInteger(port) ||
    port < 1024 ||
    port > 65535 ||
    !['127.0.0.1', 'localhost', '[::1]'].includes(api.hostname) ||
    !/^v[1-9]\d*$/.test(version)
  ) {
    throw new Error('Admin development proxy requires a loopback API and a valid version.');
  }

  return {
    root,
    base: '/admin/',
    plugins: [
      react(),
      tailwindcss(),
      {
        name: 'canonical-portal-route',
        configureServer(server) {
          server.middlewares.use((request, response, next) => {
            if (request.url === '/admin') {
              response.writeHead(302, { Location: '/admin/' });
              response.end();
              return;
            }
            next();
          });
        },
      },
    ],
    server: {
      host,
      port,
      strictPort: true,
      proxy: {
        '/telemetry/v1/traces': { target },
        '/admin/config': { target },
        [`/${version}/`]: { target },
      },
    },
    build: {
      outDir: fileURLToPath(new URL('./dist', import.meta.url)),
      emptyOutDir: true,
      target: 'es2022',
      sourcemap: false,
      manifest: true,
    },
  };
});
