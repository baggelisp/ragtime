import { useMutation } from '@tanstack/react-query'
import { useEffect, useReducer, useRef } from 'react'
import { ChatApi } from '@/api/ChatApi'
import type { ChatMode } from '@/constants/chat.constant'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import type { ChatEvent } from '@/schemas/chat.schema'
import type { Conversation } from '@/schemas/conversation.schema'
import { ChatEventUtility } from '@/utils/ChatEventUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import {
    chatReducer,
    createChatState,
    type ChatAction,
    type Exchange,
} from './chat.reducer'

type StreamVariables = {
    id: string
    question: string
    conversationId: string | null
    collectionIds: string[] | null
    mode: ChatMode
    signal: AbortSignal
}

type StartParams = { id: string; question: string; mode: ChatMode }

type UseChatParams = {
    stored: Conversation | null
    collectionIds: string[] | null
    mode: ChatMode
    onAnswered: (conversationId: string) => void
}

export const useChat = ({
    stored,
    collectionIds,
    mode,
    onAnswered,
}: UseChatParams) => {
    const [state, dispatch] = useReducer(chatReducer, stored, createChatState)
    const controllerRef = useRef<AbortController | null>(null)
    const isStreaming = state.exchanges.some(
        (exchange) => exchange.status === 'streaming',
    )

    const stream = useMutation({
        mutationFn: async ({ id, ...request }: StreamVariables) => {
            for await (const sseEvent of ChatApi.ask(request)) {
                // Left or stopped: nothing more belongs on this screen.
                if (request.signal.aborted) return

                const event = ChatEventUtility.decode(sseEvent)
                const action = decideAction({ event, id })
                if (action) dispatch(action)
                if (
                    action?.type === 'completed'
                    && action.conversationId !== null
                ) {
                    onAnswered(action.conversationId)
                }
            }
            // Ignored after `done` or `error`: only a cut off stream is still open.
            dispatch({
                type: 'failed',
                id,
                code: ERROR_CODES.streamInterrupted,
            })
        },
        onError: (error, { id, signal }) => {
            if (signal.aborted) return

            dispatch({
                type: 'failed',
                id,
                code: HttpUtility.decideErrorCode(error),
            })
        },
    })

    useEffect(() => () => controllerRef.current?.abort(), [])

    const start = ({ id, question, mode }: StartParams) => {
        const controller = new AbortController()
        controllerRef.current = controller
        stream.mutate({
            id,
            question,
            conversationId: state.conversationId,
            collectionIds,
            mode,
            signal: controller.signal,
        })
    }

    const isNothingSearched = collectionIds?.length === 0

    const ask = (question: string) => {
        if (isStreaming || isNothingSearched) return

        const id = crypto.randomUUID()
        dispatch({ type: 'asked', id, question })
        start({ id, question, mode })
    }

    const restart = (exchange: Exchange, restartMode: ChatMode) => {
        if (isStreaming || isNothingSearched) return

        dispatch({ type: 'retried', id: exchange.id })
        start({
            id: exchange.id,
            question: exchange.question,
            mode: restartMode,
        })
    }

    const retry = (exchange: Exchange) => restart(exchange, mode)

    /** For a model that cannot run the agent. */
    const retryAsAnswer = (exchange: Exchange) => restart(exchange, 'answer')

    const stop = () => {
        const current = state.exchanges.find(
            (exchange) => exchange.status === 'streaming',
        )
        if (!current) return

        dispatch({ type: 'stopped', id: current.id })
        controllerRef.current?.abort()
    }

    const latest =
        state.exchanges.find((exchange) => exchange.id === state.latestId)
        ?? null

    return {
        exchanges: state.exchanges,
        latest,
        isStreaming,
        ask,
        retry,
        retryAsAnswer,
        stop,
    }
}

type DecideActionParams = { event: ChatEvent | null; id: string }

const decideAction = ({ event, id }: DecideActionParams): ChatAction | null => {
    switch (event?.type) {
        case 'token':
            return { type: 'tokenReceived', id, text: event.text }
        case 'citation':
            return { type: 'citationReceived', id, citation: event.citation }
        case 'tool':
            return { type: 'toolReceived', id, step: event.step }
        case 'done':
            return {
                type: 'completed',
                id,
                conversationId: event.conversationId,
            }
        case 'error':
            return { type: 'failed', id, code: event.code }
        default:
            return null
    }
}
