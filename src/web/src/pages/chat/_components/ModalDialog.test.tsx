import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import ModalDialog from './ModalDialog'

const renderDialog = () => {
    const handleClose = vi.fn()
    render(
        <ModalDialog titleId="title" onClose={handleClose}>
            <p id="title">Passage</p>
        </ModalDialog>,
    )

    return { handleClose, dialog: screen.getByRole('dialog') }
}

describe('ModalDialog', () => {
    it('closes on a click on the backdrop', () => {
        const { handleClose, dialog } = renderDialog()

        fireEvent.pointerDown(dialog)
        fireEvent.click(dialog)

        expect(handleClose).toHaveBeenCalled()
    })

    it('stays open when a drag from inside ends on the backdrop', () => {
        const { handleClose, dialog } = renderDialog()

        fireEvent.pointerDown(screen.getByText('Passage'))
        fireEvent.click(dialog)

        expect(handleClose).not.toHaveBeenCalled()
    })
})
