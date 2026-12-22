import { describe, expect, it } from 'vitest'
import {
    chatReducer,
    createChatState,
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
            steps: [],
        })
    })

    it('remembers the exchange that started last, also after a retry', () => {
        const actions: ChatAction[] = [
            asked,
            { type: 'failed', id: '1', code: 'network' },
            { type: 'asked', id: '2', question: 'r' },
            { type: 'completed', id: '2', conversationId: 'c' },
        ]
        const retried: ChatAction[] = [...actions, { type: 'retried', id: '1' }]

        const latest = (list: ChatAction[]) =>
            list.reduce(chatReducer, INITIAL_CHAT_STATE).latestId

        expect(latest([])).toBeNull()
        expect(latest(actions)).toBe('2')
        expect(latest(retried)).toBe('1')
    })

    it('takes the conversation from a finished answer only', () => {
        const after = (actions: ChatAction[]) =>
            actions.reduce(chatReducer, INITIAL_CHAT_STATE).conversationId
        const done: ChatAction = {
            type: 'completed',
            id: '1',
            conversationId: 'c',
        }

        expect(after([asked])).toBeNull()
        expect(after([asked, done])).toBe('c')
        expect(after([asked, { type: 'stopped', id: '1' }, done])).toBeNull()
    })

    it('starts from a stored conversation', () => {
        expect(createChatState(null)).toEqual(INITIAL_CHAT_STATE)

        const state = createChatState({
            id: 'c',
            title: 'q',
            exchanges: [
                { id: 'e', question: 'q', answer: 'a', citations: [citation] },
            ],
        })

        expect(state.conversationId).toBe('c')
        expect(state.latestId).toBeNull()
        expect(state.exchanges[0]).toMatchObject({
            id: 'e',
            status: 'done',
            errorCode: null,
        })
    })

    it('collects tokens and citations, then completes', () => {
        const [exchange] = reduce([
            asked,
            { type: 'tokenReceived', id: '1', text: 'a' },
            { type: 'tokenReceived', id: '1', text: 'b' },
            { type: 'citationReceived', id: '1', citation },
            { type: 'completed', id: '1', conversationId: 'c' },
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
            steps: [],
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

    it('keeps one line per tool call and updates it when it ends', () => {
        const step = {
            id: 't',
            name: 'search_documents',
            status: 'started',
            detail: 'fines',
        } as const

        const [exchange] = reduce([
            asked,
            { type: 'toolReceived', id: '1', step },
            {
                type: 'toolReceived',
                id: '1',
                step: { ...step, status: 'finished', detail: null },
            },
        ])

        expect(exchange?.steps).toEqual([{ ...step, status: 'finished' }])
    })
})
