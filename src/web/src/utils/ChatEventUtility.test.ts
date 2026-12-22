import { describe, expect, it } from 'vitest'
import { ChatEventUtility } from '@/utils/ChatEventUtility'

describe('ChatEventUtility.decode', () => {
    it('returns null for null, empty data, bad JSON and unknown events', () => {
        expect(ChatEventUtility.decode(null)).toBeNull()
        expect(ChatEventUtility.decode({ event: 'token', data: '' })).toBeNull()
        expect(
            ChatEventUtility.decode({ event: 'token', data: '{' }),
        ).toBeNull()
        expect(
            ChatEventUtility.decode({ event: 'token', data: '{"text":1}' }),
        ).toBeNull()
        expect(ChatEventUtility.decode({ event: 'x', data: '{}' })).toBeNull()
    })

    it('decodes each event of the contract', () => {
        const citation = {
            index: 1,
            documentId: 'd',
            documentName: 'n',
            chunkId: 'c',
            preview: 'p',
        }

        expect(
            ChatEventUtility.decode({ event: 'token', data: '{"text":"a"}' }),
        ).toEqual({ type: 'token', text: 'a' })
        expect(
            ChatEventUtility.decode({
                event: 'citation',
                data: JSON.stringify(citation),
            }),
        ).toEqual({ type: 'citation', citation })
        expect(
            ChatEventUtility.decode({
                event: 'done',
                data: '{"conversationId":"c","usage":{"promptTokens":0,"completionTokens":null}}',
            }),
        ).toEqual({ type: 'done', conversationId: 'c' })
        expect(
            ChatEventUtility.decode({
                event: 'error',
                data: '{"code":"generation_failed"}',
            }),
        ).toEqual({ type: 'error', code: 'generation_failed' })
    })

    it('reads a tool step, also for a tool it does not know', () => {
        const payload = {
            id: '1',
            name: 'read_minds',
            status: 'started',
            detail: null,
        }

        expect(
            ChatEventUtility.decode({
                event: 'tool',
                data: JSON.stringify(payload),
            }),
        ).toEqual({ type: 'tool', step: payload })
    })

    it('skips a tool step it cannot read', () => {
        expect(
            ChatEventUtility.decode({ event: 'tool', data: '{"id":"1"}' }),
        ).toBeNull()
    })
})
