import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { z } from 'zod'
import App from '@/App'
import '@/i18n'
import '@/index.css'

// The content security policy forbids eval, which zod would otherwise try.
z.config({ jitless: true })

const ROOT_ELEMENT_ID = 'root'
const rootElement = document.getElementById(ROOT_ELEMENT_ID)

if (!rootElement) throw new Error(`Missing #${ROOT_ELEMENT_ID} in index.html`)

createRoot(rootElement).render(
    <StrictMode>
        <App />
    </StrictMode>,
)
