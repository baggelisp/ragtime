import { useState } from 'react'

export const useSelection = <Item>() => {
    const [selected, setSelected] = useState<Item | null>(null)

    const select = (item: Item) => setSelected(item)
    const clear = () => setSelected(null)

    return { selected, select, clear }
}
