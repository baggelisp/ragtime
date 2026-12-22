import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from '@/App'
import '@/i18n'
import '@/index.css'

const ROOT_ELEMENT_ID = 'root'
const rootElement = document.getElementById(ROOT_ELEMENT_ID)

if (!rootElement) throw new Error(`Missing #${ROOT_ELEMENT_ID} in index.html`)

createRoot(rootElement).render(
    <StrictMode>
        <App />
    </StrictMode>,
)
