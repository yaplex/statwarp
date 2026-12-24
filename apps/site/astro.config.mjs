// @ts-check
import { defineConfig } from 'astro/config';
import sitemap from '@astrojs/sitemap';
import tailwindcss from '@tailwindcss/vite';
import { siteUrl } from './src/config/site.ts';

// https://astro.build/config
export default defineConfig({
  site: siteUrl,
  // The sitemap needs absolute URLs, so it is left out until siteUrl is set.
  integrations: siteUrl ? [sitemap()] : [],
  // Keep the space when a line breaks before a link or bold text; the default ('jsx') removes it.
  compressHTML: true,
  build: { format: 'directory' },
  vite: { plugins: [tailwindcss()] },
});
