import { CHAT_MODES, type ChatMode } from '@/constants/chat.constant'

const STORAGE_KEY = 'ragtime.mode'

export class ChatModeUtility {
    static readStored(): ChatMode {
        try {
            const stored = window.localStorage.getItem(STORAGE_KEY)

            return CHAT_MODES.find((mode) => mode === stored) ?? 'answer'
        } catch {
            return 'answer'
        }
    }

    static store(mode: ChatMode): void {
        try {
            window.localStorage.setItem(STORAGE_KEY, mode)
        } catch {
            // Storage can be blocked. The choice then lasts for this visit.
        }
    }
}
