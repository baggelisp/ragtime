import {
    conversationListSchema,
    conversationSchema,
    type Conversation,
    type ConversationSummary,
} from '@/schemas/conversation.schema'
import { HttpUtility } from '@/utils/HttpUtility'

const CONVERSATIONS_URL = '/api/conversations'

export class ConversationsApi {
    static async list(signal: AbortSignal): Promise<ConversationSummary[]> {
        const response = await HttpUtility.request(CONVERSATIONS_URL, {
            signal,
        })

        return conversationListSchema.parse(await response.json())
    }

    static async get(id: string): Promise<Conversation> {
        const response = await HttpUtility.request(
            `${CONVERSATIONS_URL}/${encodeURIComponent(id)}`,
            {},
        )

        return conversationSchema.parse(await response.json())
    }

    static async remove(id: string): Promise<void> {
        await HttpUtility.request(
            `${CONVERSATIONS_URL}/${encodeURIComponent(id)}`,
            { method: 'DELETE' },
        )
    }
}
