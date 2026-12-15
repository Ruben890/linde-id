import './styles/admin.css';
import { createRoot } from 'react-dom/client';
import { App } from './components/app.js';
import { configureAdmin } from './configuration/browser-configuration.js';

async function start(): Promise<void> {
  const root = document.getElementById('root');
  if (!root) {
    return;
  }

  try {
    const client = await configureAdmin();
    createRoot(root).render(<App client={client} />);
  } catch {
    root.textContent = 'No se pudo cargar la configuración. Recarga la página o contacta al administrador.';
  }
}

void start();
