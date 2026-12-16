import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import pkg from './package.json' with { type: 'json' };

export default defineConfig({
  base: '/',
  plugins: [react()],
  define: {
    __APP_VERSION__: JSON.stringify(pkg.version),
  },
  test: {
    environment: 'jsdom',
    globals: true,
    pool: 'threads',
    setupFiles: './src/test/setup.ts',
  },
  server: {
    port: 3001,
    proxy: {
      '/api': {
        target: process.env.VITE_ONBOARDING_URL || 'http://localhost:7895',
        changeOrigin: true,
      },
    },
  },
});
