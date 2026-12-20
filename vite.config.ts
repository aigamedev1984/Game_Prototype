import { defineConfig } from 'vite';

export default defineConfig({
  // GitHub Pages project sites are served from /<repository-name>/.
  base: '/Game_Prototype/',
  build: { target: 'es2022', sourcemap: true },
});
