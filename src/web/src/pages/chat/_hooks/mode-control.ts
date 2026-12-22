import type { ChatMode } from '@/constants/chat.constant'

export type ModeControl = {
    mode: ChatMode
    change: (mode: ChatMode) => void
}
