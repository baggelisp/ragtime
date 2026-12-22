import { useState } from 'react'
import type { ChatMode } from '@/constants/chat.constant'
import { ChatModeUtility } from '@/utils/ChatModeUtility'
import type { ModeControl } from './mode-control'

export const useChatMode = (): ModeControl => {
    const [mode, setMode] = useState(() => ChatModeUtility.readStored())

    const change = (next: ChatMode) => {
        setMode(next)
        ChatModeUtility.store(next)
    }

    return { mode, change }
}
