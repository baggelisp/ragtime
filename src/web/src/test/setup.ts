import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'
import '@/i18n'

// jsdom has no modal dialogs yet.
HTMLDialogElement.prototype.showModal = function showModal() {
    this.open = true
}

HTMLDialogElement.prototype.close = function close() {
    this.open = false
    this.dispatchEvent(new Event('close'))
}

afterEach(cleanup)
