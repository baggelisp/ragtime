import {
    CONVERSATION_PATH,
    NEW_CONVERSATION_PATH,
} from '@/constants/route.constant'

export class RouteUtility {
    static toConversation(id: string | null): string {
        if (!id) return NEW_CONVERSATION_PATH

        return CONVERSATION_PATH.replace(
            ':conversationId',
            encodeURIComponent(id),
        )
    }
}
