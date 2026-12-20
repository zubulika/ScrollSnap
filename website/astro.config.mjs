import {defineConfig} from 'astro/config'
import tailwind from '@tailwindcss/vite'
import sitemap from '@astrojs/sitemap'
export default defineConfig({
 site: 'https://zubulika.github.io',
 base: process.env.GITHUB_ACTIONS ? '/ScrollSnap' : '/',
 integrations:[sitemap()], server:{port:48371},
 vite:{plugins:[tailwind()],server:{strictPort:true}}
})
