import { useState } from 'react'

/** Ties a citation in the text to its source card while either is pointed at. */
export const useActiveSource = () => {
    const [index, setIndex] = useState<number | null>(null)

    const activate = (next: number | null) => setIndex(next)

    return { index, activate }
}
