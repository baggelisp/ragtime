import type { Citation, ToolStep } from '@/schemas/chat.schema'
import type { Conversation } from '@/schemas/conversation.schema'

export type ExchangeStatus = 'streaming' | 'done' | 'stopped' | 'failed'

export type Exchange = {
    id: string
    question: string
    answer: string
    citations: Citation[]
    /** Never stored: a reloaded answer has none. */
    steps: ToolStep[]
    status: ExchangeStatus
    errorCode: string | null
}

export type ChatState = {
    /** Null until the first answer of a new conversation is finished. */
    conversationId: string | null
    exchanges: Exchange[]
    /** The exchange whose answer started last: a retry can be an older one. */
    latestId: string | null
}

export type ChatAction =
    | { type: 'asked'; id: string; question: string }
    | { type: 'tokenReceived'; id: string; text: string }
    | { type: 'citationReceived'; id: string; citation: Citation }
    | { type: 'toolReceived'; id: string; step: ToolStep }
    | { type: 'completed'; id: string; conversationId: string | null }
    | { type: 'failed'; id: string; code: string }
    | { type: 'stopped'; id: string }
    | { type: 'retried'; id: string }

export const INITIAL_CHAT_STATE: ChatState = {
    conversationId: null,
    exchanges: [],
    latestId: null,
}

export const createChatState = (stored: Conversation | null): ChatState => {
    if (!stored) return INITIAL_CHAT_STATE

    return {
        conversationId: stored.id,
        exchanges: stored.exchanges.map((exchange) => ({
            ...exchange,
            steps: [],
            status: 'done',
            errorCode: null,
        })),
        latestId: null,
    }
}

const createExchange = (id: string, question: string): Exchange => ({
    id,
    question,
    answer: '',
    citations: [],
    steps: [],
    status: 'streaming',
    errorCode: null,
})

/** A call keeps its line: its end replaces its start. */
const upsertStep = ({ steps }: Exchange, step: ToolStep): ToolStep[] => {
    const started = steps.find((known) => known.id === step.id)
    if (!started) return [...steps, step]

    const ended = { ...step, detail: step.detail ?? started.detail }

    return steps.map((known) => (known === started ? ended : known))
}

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
        case 'toolReceived':
            return { ...exchange, steps: upsertStep(exchange, action.step) }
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
            conversationId: state.conversationId,
            exchanges: [...state.exchanges, exchange],
            latestId: action.id,
        }
    }

    // A stopped or failed exchange is not stored, so its late `done` names nothing.
    const isStored =
        action.type === 'completed'
        && action.conversationId !== null
        && state.exchanges.some(
            (exchange) =>
                exchange.id === action.id && exchange.status === 'streaming',
        )

    return {
        conversationId: isStored ? action.conversationId : state.conversationId,
        latestId: action.type === 'retried' ? action.id : state.latestId,
        exchanges: state.exchanges.map((exchange) =>
            exchange.id === action.id
                ? applyAction(exchange, action)
                : exchange,
        ),
    }
}
