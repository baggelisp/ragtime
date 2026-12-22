import { useCallback, type MouseEvent, type ReactNode } from 'react'

type ModalDialogProps = {
    titleId: string
    children: ReactNode
    onClose: () => void
}

/**
 * The native modal keeps focus inside, closes on Escape and gives focus back.
 * Close it with a `method="dialog"` form, so that it closes before it leaves the page.
 */
const ModalDialog = ({ titleId, children, onClose }: ModalDialogProps) => {
    const openOnMount = useCallback((dialog: HTMLDialogElement | null) => {
        if (dialog && !dialog.open) dialog.showModal()
    }, [])

    const handleClick = (event: MouseEvent<HTMLDialogElement>) => {
        // Only the backdrop: everything inside sits in the child element.
        if (event.target === event.currentTarget) event.currentTarget.close()
    }

    return (
        <dialog
            ref={openOnMount}
            aria-labelledby={titleId}
            onClose={onClose}
            onClick={handleClick}
            className="m-0 mt-auto max-h-[85dvh] w-full max-w-none overflow-y-auto rounded-t-2xl border border-line bg-surface text-ink shadow-2xl backdrop:bg-black/60 md:m-auto md:max-w-2xl md:rounded-2xl"
        >
            <div className="flex flex-col gap-4 p-5 md:p-7">{children}</div>
        </dialog>
    )
}

export default ModalDialog
