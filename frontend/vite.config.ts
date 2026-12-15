/// <reference types="vitest/config" />
import { defineConfig, loadEnv } from "vite";
import react from '@vitejs/plugin-react';
import { fileURLToPath, URL } from "node:url";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  // Em dev, o Vite repassa /api e /hubs para o API Gateway (sem CORS no navegador)
  const gateway = env.VITE_GATEWAY_URL || 'http://localhost:5000';

  return {
    plugins: [react()],
    resolve: {
      alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
    },
    build: { chunkSizeWarningLimit: 1200 },
    server: {
      port: 5173,
      proxy: {
        // xfwd: envia o X-Forwarded-For, usado pelo gateway no rate limit por cliente
        '/api': { target: gateway, changeOrigin: true, xfwd: true },
        '/hubs': { target: gateway, changeOrigin: true, ws: true, xfwd: true },
      },
    },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: ['./src/setupTests.ts'],
      include: ['src/**/*.test.{ts,tsx}'],
      css: false,
    },
  };
});