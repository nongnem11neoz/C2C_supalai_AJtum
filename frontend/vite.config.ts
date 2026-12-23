import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'VITE_');
  const proxy = { '/api': { target: env.VITE_API_PROXY_TARGET || 'http://127.0.0.1:4000', changeOrigin: true } };
  return {
    plugins: [react()],
    server: { host: 'localhost', port: 5173, proxy },
    preview: { host: 'localhost', port: 4173, proxy },
  };
});
