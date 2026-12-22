import { useState } from 'react'

export type CollectionSelection = {
    excludedIds: string[]
    toggle: (id: string) => void
}

/** Keeps what is left out, so that everything new is searched from the start. */
export const useCollectionSelection = (): CollectionSelection => {
    const [excludedIds, setExcludedIds] = useState<string[]>([])

    const toggle = (id: string) => {
        setExcludedIds((current) =>
            current.includes(id)
                ? current.filter((excluded) => excluded !== id)
                : [...current, id],
        )
    }

    return { excludedIds, toggle }
}
