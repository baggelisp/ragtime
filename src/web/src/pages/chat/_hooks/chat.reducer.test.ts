import { describe, expect, it } from 'vitest'
import {
    chatReducer,
    INITIAL_CHAT_STATE,
    type ChatAction,
} from './chat.reducer'

const citation = {
    index: 1,
    documentId: 'd',
    documentName: 'n',
    chunkId: 'c',
    preview: 'p',
}

const reduce = (actions: ChatAction[]) =>
    actions.reduce(chatReducer, INITIAL_CHAT_STATE).exchanges

const asked: ChatAction = { type: 'asked', id: '1', question: 'q' }

describe('chatReducer', () => {
    it('starts a streaming exchange and keeps earlier ones', () => {
        const exchanges = reduce([
            asked,
            { type: 'asked', id: '2', question: 'r' },
        ])

        expect(exchanges.map((exchange) => exchange.question)).toEqual([
            'q',
            'r',
        ])
        expect(exchanges[0]).toMatchObject({
            answer: '',
            citations: [],
            status: 'streaming',
            errorCode: null,
        })
    })

    it('collects tokens and citations, then completes', () => {
        const [exchange] = reduce([
            asked,
            { type: 'tokenReceived', id: '1', text: 'a' },
            { type: 'tokenReceived', id: '1', text: 'b' },
            { type: 'citationReceived', id: '1', citation },
            { type: 'completed', id: '1' },
        ])

        expect(exchange).toMatchObject({
            answer: 'ab',
            citations: [citation],
            status: 'done',
        })
    })

    it('records a failure and clears it on retry', () => {
        const failed: ChatAction[] = [
            asked,
            { type: 'tokenReceived', id: '1', text: 'a' },
            { type: 'failed', id: '1', code: 'generation_failed' },
        ]

        expect(reduce(failed)[0]).toMatchObject({
            status: 'failed',
            errorCode: 'generation_failed',
        })
        expect(reduce([...failed, { type: 'retried', id: '1' }])[0]).toEqual({
            id: '1',
            question: 'q',
            answer: '',
            citations: [],
            status: 'streaming',
            errorCode: null,
        })
    })

    it('ignores what arrives after a stop', () => {
        const [exchange] = reduce([
            asked,
            { type: 'stopped', id: '1' },
            { type: 'tokenReceived', id: '1', text: 'late' },
            { type: 'failed', id: '1', code: 'network' },
        ])

        expect(exchange).toMatchObject({ answer: '', status: 'stopped' })
    })
})
