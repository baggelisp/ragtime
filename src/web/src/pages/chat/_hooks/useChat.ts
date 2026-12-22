import { useMutation } from '@tanstack/react-query'
import { useEffect, useReducer, useRef } from 'react'
import { ChatApi } from '@/api/ChatApi'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import type { ChatEvent } from '@/schemas/chat.schema'
import { ChatEventUtility } from '@/utils/ChatEventUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import {
    chatReducer,
    INITIAL_CHAT_STATE,
    type ChatAction,
    type Exchange,
} from './chat.reducer'

type StreamVariables = { id: string; question: string; signal: AbortSignal }

export const useChat = () => {
    const [state, dispatch] = useReducer(chatReducer, INITIAL_CHAT_STATE)
    const controllerRef = useRef<AbortController | null>(null)
    const isStreaming = state.exchanges.some(
        (exchange) => exchange.status === 'streaming',
    )

    const stream = useMutation({
        mutationFn: async ({ id, question, signal }: StreamVariables) => {
            for await (const sseEvent of ChatApi.ask({ question, signal })) {
                const event = ChatEventUtility.decode(sseEvent)
                const action = decideAction({ event, id })
                if (action) dispatch(action)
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

    const start = (id: string, question: string) => {
        const controller = new AbortController()
        controllerRef.current = controller
        stream.mutate({ id, question, signal: controller.signal })
    }

    const ask = (question: string) => {
        if (isStreaming) return

        const id = crypto.randomUUID()
        dispatch({ type: 'asked', id, question })
        start(id, question)
    }

    const retry = (exchange: Exchange) => {
        if (isStreaming) return

        dispatch({ type: 'retried', id: exchange.id })
        start(exchange.id, exchange.question)
    }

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
        case 'done':
            return { type: 'completed', id }
        case 'error':
            return { type: 'failed', id, code: event.code }
        default:
            return null
    }
}
