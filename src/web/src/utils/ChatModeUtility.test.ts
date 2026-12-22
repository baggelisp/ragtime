import { afterEach, describe, expect, it, vi } from 'vitest'
import { ChatModeUtility } from '@/utils/ChatModeUtility'

describe('ChatModeUtility', () => {
    afterEach(() => {
        window.localStorage.clear()
        vi.restoreAllMocks()
    })

    it('reads Answer when nothing usable is stored', () => {
        expect(ChatModeUtility.readStored()).toBe('answer')

        window.localStorage.setItem('ragtime.mode', 'turbo')

        expect(ChatModeUtility.readStored()).toBe('answer')
    })

    it('reads back what was stored', () => {
        ChatModeUtility.store('agent')

        expect(ChatModeUtility.readStored()).toBe('agent')
    })

    it('tolerates blocked storage', () => {
        vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
            throw new DOMException('', 'SecurityError')
        })
        vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
            throw new DOMException('', 'SecurityError')
        })

        expect(() => ChatModeUtility.store('agent')).not.toThrow()
        expect(ChatModeUtility.readStored()).toBe('answer')
    })
})
