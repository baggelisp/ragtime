import type { Citation } from '@/schemas/chat.schema'
import type { Conversation } from '@/schemas/conversation.schema'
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
}

const ChatThreadContent = ({
    stored,
    conversationId,
    viewKey,
    isAsking,
}: ChatThreadContentProps) => {
    const handleAnswered = useConversationAddress({
        routeId: conversationId,
        viewKey,
    })
    const chat = useChat({ stored, onAnswered: handleAnswered })
    const source = useSelection<Citation>()

    return (
        <main className="flex min-w-0 flex-1 flex-col">
            <ChatConversation
                exchanges={chat.exchanges}
                onAsk={chat.ask}
                onRetry={chat.retry}
                onOpenSource={source.select}
            />
            <ChatQuestionForm
                isAutoFocused={isAsking}
                isStreaming={chat.isStreaming}
                onAsk={chat.ask}
                onStop={chat.stop}
            />
            <ChatAnnouncer exchange={chat.latest} />
            <PassageDialog citation={source.selected} onClose={source.clear} />
        </main>
    )
}

export default ChatThreadContent
