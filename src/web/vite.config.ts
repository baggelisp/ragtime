import { fileURLToPath } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const DEFAULT_API_URL = 'http://localhost:5180'
const DEFAULT_PORT = 5173

// Aspire passes the address of the API and the port to listen on.
const apiUrl = process.env.API_HTTPS ?? process.env.API_HTTP ?? DEFAULT_API_URL

export default defineConfig({
    plugins: [react(), tailwindcss()],
    resolve: {
        alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
    },
    build: {
        rolldownOptions: {
            output: {
                // Libraries change less often than the app, so they are cached on their own.
                codeSplitting: {
                    groups: [
                        {
                            name: 'react',
                            test: /node_modules[\\/](react|react-dom|react-router|scheduler)[\\/]/,
                            priority: 2,
                        },
                        { name: 'vendor', test: /node_modules/, priority: 1 },
                    ],
                },
            },
        },
    },
    server: {
        port: Number(process.env.PORT ?? DEFAULT_PORT),
        proxy: { '/api': apiUrl },
    },
    test: {
        environment: 'jsdom',
        setupFiles: ['./src/test/setup.ts'],
    },
})
