import type { Citation } from '@/schemas/chat.schema'
import type { Conversation } from '@/schemas/conversation.schema'
import type { SearchScope } from '../../_hooks/search-scope'
import { useChat } from '../../_hooks/useChat'
import { useConversationAddress } from '../../_hooks/useConversationAddress'
import { useSelection } from '../../_hooks/useSelection'
import ChatAnnouncer from '../ChatAnnouncer'
import ChatConversation from '../ChatConversation'
import ChatQuestionForm from '../chat-question-form/ChatQuestionForm'
import PassageDialog from '../passage-dialog/PassageDialog'

type ChatThreadContentProps = {
    stored: Conversation | null
    conversationId: string | null
    viewKey: string
    isAsking: boolean
    scope: SearchScope
}

const ChatThreadContent = ({
    stored,
    conversationId,
    viewKey,
    isAsking,
    scope,
}: ChatThreadContentProps) => {
    const handleAnswered = useConversationAddress({
        routeId: conversationId,
        viewKey,
    })
    const chat = useChat({
        stored,
        collectionIds: scope.collectionIds,
        onAnswered: handleAnswered,
    })
    const isBlocked = scope.collectionIds?.length === 0
    const source = useSelection<Citation>()

    return (
        <main className="flex min-w-0 flex-1 flex-col">
            <ChatConversation
                exchanges={chat.exchanges}
                isBlocked={isBlocked}
                onAsk={chat.ask}
                onRetry={chat.retry}
                onOpenSource={source.select}
            />
            <ChatQuestionForm
                isAutoFocused={isAsking}
                isStreaming={chat.isStreaming}
                scope={scope}
                onAsk={chat.ask}
                onStop={chat.stop}
            />
            <ChatAnnouncer exchange={chat.latest} />
            <PassageDialog citation={source.selected} onClose={source.clear} />
        </main>
    )
}

export default ChatThreadContent
