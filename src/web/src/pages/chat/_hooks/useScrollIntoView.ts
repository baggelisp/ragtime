import { useCallback } from 'react'

export const useScrollIntoView = () =>
    useCallback((element: HTMLElement | null) => {
        element?.scrollIntoView?.({ block: 'start' })
    }, [])
