import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'
import '@/i18n'
import { SessionUtility } from '@/utils/SessionUtility'

// jsdom has no modal dialogs yet. Like a browser, closing gives focus back.
const openers = new WeakMap<HTMLDialogElement, Element | null>()

HTMLDialogElement.prototype.showModal = function showModal() {
    openers.set(this, document.activeElement)
    this.open = true
    this.querySelector('button')?.focus()
}

HTMLDialogElement.prototype.close = function close() {
    this.open = false
    const opener = openers.get(this)
    if (opener instanceof HTMLElement) opener.focus()
    this.dispatchEvent(new Event('close'))
}

// Nor does it close one when a `method="dialog"` form is submitted.
document.addEventListener('submit', (event) => {
    const form = event.target
    if (form instanceof HTMLFormElement && form.method === 'dialog') {
        event.preventDefault()
        form.closest('dialog')?.close()
    }
})

afterEach(() => {
    cleanup()
    // Each test is a new page, which has not heard from the server yet.
    SessionUtility.reset()
})
