import { defaultClientConditions, defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import pkg from './package.json' with { type: 'json' };

export default defineConfig({
  base: '/dashboard/',
  plugins: [react()],
  // armada-ai-client (sdk/typescript) is compiled from its source here, so it needs no build of its own first.
  resolve: { conditions: ['armada-source', ...defaultClientConditions] },
  define: {
    __APP_VERSION__: JSON.stringify(pkg.version),
  },
  test: {
    environment: 'jsdom',
    globals: true,
    pool: 'threads',
    setupFiles: './src/test/setup.ts',
    // A passing test takes as long as it did before; a loaded machine no longer fails one that draws a large page.
    testTimeout: 30000,
  },
  build: {
    chunkSizeWarningLimit: 1000,
  },
  server: {
    port: 3000,
    // Tests read backend enum and detail-code sources (?raw) to assert the dashboard maps every value.
    fs: { allow: ['.', '../../sdk/typescript', '../Armada.Core'] },
    proxy: {
      '/api': {
        target: process.env.VITE_ARMADA_SERVER_URL || 'http://localhost:5000',
        changeOrigin: true,
      },
      // Trying an employee talks to its A2A address.
      '/a2a': {
        target: process.env.VITE_ARMADA_SERVER_URL || 'http://localhost:5000',
        changeOrigin: true,
      },
    },
  },
});
