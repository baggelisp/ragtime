import { useCallback } from 'react'

/** A ref for a control that can disappear: focus moves to the target instead of being lost. */
export const useFocusRescue = (targetId: string) =>
    useCallback(
        (element: HTMLElement | null) => () => {
            if (document.activeElement !== element) return

            document.getElementById(targetId)?.focus({ preventScroll: true })
        },
        [targetId],
    )
