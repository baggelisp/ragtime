import { describe, expect, it } from 'vitest'
import { RouteUtility } from '@/utils/RouteUtility'

describe('RouteUtility.toConversation', () => {
    it('leads to a new question for null and empty ids', () => {
        expect(RouteUtility.toConversation(null)).toBe('/')
        expect(RouteUtility.toConversation('')).toBe('/')
    })

    it('leads to the conversation', () => {
        expect(RouteUtility.toConversation('a b')).toBe('/conversations/a%20b')
    })
})
