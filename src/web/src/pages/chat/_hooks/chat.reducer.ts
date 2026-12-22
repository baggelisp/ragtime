import type { Citation } from '@/schemas/chat.schema'

export type ExchangeStatus = 'streaming' | 'done' | 'stopped' | 'failed'

export type Exchange = {
    id: string
    question: string
    answer: string
    citations: Citation[]
    status: ExchangeStatus
    errorCode: string | null
}

export type ChatState = {
    exchanges: Exchange[]
    /** The exchange whose answer started last: a retry can be an older one. */
    latestId: string | null
}

export type ChatAction =
    | { type: 'asked'; id: string; question: string }
    | { type: 'tokenReceived'; id: string; text: string }
    | { type: 'citationReceived'; id: string; citation: Citation }
    | { type: 'completed'; id: string }
    | { type: 'failed'; id: string; code: string }
    | { type: 'stopped'; id: string }
    | { type: 'retried'; id: string }

export const INITIAL_CHAT_STATE: ChatState = {
    exchanges: [],
    latestId: null,
}

const createExchange = (id: string, question: string): Exchange => ({
    id,
    question,
    answer: '',
    citations: [],
    status: 'streaming',
    errorCode: null,
})

const applyAction = (exchange: Exchange, action: ChatAction): Exchange => {
    if (action.type === 'retried') {
        return createExchange(exchange.id, exchange.question)
    }
    // Whatever still arrives after a stop or a failure belongs to no one.
    if (exchange.status !== 'streaming') return exchange

    switch (action.type) {
        case 'tokenReceived':
            return { ...exchange, answer: exchange.answer + action.text }
        case 'citationReceived':
            return {
                ...exchange,
                citations: [...exchange.citations, action.citation],
            }
        case 'completed':
            return { ...exchange, status: 'done' }
        case 'failed':
            return { ...exchange, status: 'failed', errorCode: action.code }
        case 'stopped':
            return { ...exchange, status: 'stopped' }
        default:
            return exchange
    }
}

export const chatReducer = (
    state: ChatState,
    action: ChatAction,
): ChatState => {
    if (action.type === 'asked') {
        const exchange = createExchange(action.id, action.question)

        return {
            exchanges: [...state.exchanges, exchange],
            latestId: action.id,
        }
    }

    return {
        latestId: action.type === 'retried' ? action.id : state.latestId,
        exchanges: state.exchanges.map((exchange) =>
            exchange.id === action.id
                ? applyAction(exchange, action)
                : exchange,
        ),
    }
}
