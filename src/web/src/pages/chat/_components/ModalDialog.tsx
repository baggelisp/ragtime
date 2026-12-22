import {
    useCallback,
    useRef,
    type MouseEvent,
    type PointerEvent,
    type ReactNode,
} from 'react'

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

    // A click lands on the dialog too when a text selection is dragged out of it.
    const isPressOnBackdropRef = useRef(false)

    const handlePointerDown = (event: PointerEvent<HTMLDialogElement>) => {
        isPressOnBackdropRef.current = event.target === event.currentTarget
    }
    const handleClick = (event: MouseEvent<HTMLDialogElement>) => {
        // Only the backdrop: everything inside sits in the child element.
        const isOnBackdrop = event.target === event.currentTarget
        if (isOnBackdrop && isPressOnBackdropRef.current) {
            event.currentTarget.close()
        }
    }

    return (
        <dialog
            ref={openOnMount}
            aria-labelledby={titleId}
            onClose={onClose}
            onPointerDown={handlePointerDown}
            onClick={handleClick}
            className="m-0 mt-auto max-h-[85dvh] w-full max-w-none overflow-y-auto rounded-t-2xl border border-line bg-surface text-ink shadow-2xl backdrop:bg-black/60 md:m-auto md:max-w-2xl md:rounded-2xl"
        >
            <div className="flex flex-col gap-4 p-5 md:p-7">{children}</div>
        </dialog>
    )
}

export default ModalDialog
