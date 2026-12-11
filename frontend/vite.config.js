import { fileURLToPath } from 'node:url';
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    fs: { allow: [fileURLToPath(new URL('../', import.meta.url))] },
    proxy: { '/api': { target: process.env.PORTFOLIO_API_URL || 'http://localhost:5242', changeOrigin: true } },
  },
});
