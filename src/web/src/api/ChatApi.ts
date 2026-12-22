import { ApiError } from '@/api/ApiError'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { HttpUtility } from '@/utils/HttpUtility'
import { SseParser, type SseEvent } from '@/utils/SseParser'

export type AskParams = { question: string; signal: AbortSignal }

export class ChatApi {
    static async *ask({
        question,
        signal,
    }: AskParams): AsyncGenerator<SseEvent> {
        const response = await HttpUtility.request('/api/chat', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ question }),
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
