import { useState } from 'react'

export const useToggle = () => {
    const [isOn, setIsOn] = useState(false)

    const toggle = () => setIsOn((current) => !current)

    const close = () => setIsOn(false)

    return { isOn, toggle, close }
}
