import {
    citationSchema,
    doneSchema,
    streamErrorSchema,
    tokenSchema,
    toolSchema,
    type ChatEvent,
} from '@/schemas/chat.schema'
import { JsonUtility } from '@/utils/JsonUtility'
import type { SseEvent } from '@/utils/SseParser'

export class ChatEventUtility {
    static decode(sseEvent: SseEvent | null): ChatEvent | null {
        if (!sseEvent) return null

        const payload = JsonUtility.parse(sseEvent.data)

        switch (sseEvent.event) {
            case 'token': {
                const token = tokenSchema.safeParse(payload)

                return token.success
                    ? { type: 'token', text: token.data.text }
                    : null
            }
            case 'citation': {
                const citation = citationSchema.safeParse(payload)

                return citation.success
                    ? { type: 'citation', citation: citation.data }
                    : null
            }
            case 'tool': {
                const step = toolSchema.safeParse(payload)

                return step.success ? { type: 'tool', step: step.data } : null
            }
            case 'done': {
                const done = doneSchema.safeParse(payload)

                return done.success
                    ? {
                          type: 'done',
                          conversationId: done.data.conversationId,
                      }
                    : null
            }
            case 'error': {
                const error = streamErrorSchema.safeParse(payload)

                return error.success
                    ? { type: 'error', code: error.data.code }
                    : null
            }
            default:
                return null
        }
    }
}
