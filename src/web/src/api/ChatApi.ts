import { ApiError } from '@/api/ApiError'
import type { ChatMode } from '@/constants/chat.constant'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { HttpUtility } from '@/utils/HttpUtility'
import { SseParser, type SseEvent } from '@/utils/SseParser'

export type AskParams = {
    question: string
    conversationId: string | null
    /** Null searches everything. */
    collectionIds: string[] | null
    mode: ChatMode
    signal: AbortSignal
}

export class ChatApi {
    static async *ask({
        question,
        conversationId,
        collectionIds,
        mode,
        signal,
    }: AskParams): AsyncGenerator<SseEvent> {
        const response = await HttpUtility.request('/api/chat', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                question,
                conversationId,
                collectionIds,
                mode,
            }),
            signal,
        })

        try {
            yield* SseParser.parse(response.body)
        } catch (error) {
            if (signal.aborted) throw error

            throw new ApiError(ERROR_CODES.streamInterrupted)
        }
    }
}
