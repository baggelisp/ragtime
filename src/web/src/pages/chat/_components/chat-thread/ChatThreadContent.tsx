import type { Citation } from '@/schemas/chat.schema'
import type { Conversation } from '@/schemas/conversation.schema'
import type { Exchange } from '../../_hooks/chat.reducer'
import type { ModeControl } from '../../_hooks/mode-control'
import type { SearchScope } from '../../_hooks/search-scope'
import { useChat } from '../../_hooks/useChat'
import { useConversationAddress } from '../../_hooks/useConversationAddress'
import { useSelection } from '../../_hooks/useSelection'
import ChatAnnouncer from '../ChatAnnouncer'
import ChatConversation from '../ChatConversation'
import ChatEmptyStateExampleList from '../chat-empty-state/ChatEmptyStateExampleList'
import ChatQuestionForm from '../chat-question-form/ChatQuestionForm'
import PassageDialog from '../passage-dialog/PassageDialog'

type ChatThreadContentProps = {
    stored: Conversation | null
    conversationId: string | null
    viewKey: string
    isAsking: boolean
    scope: SearchScope
    modeControl: ModeControl
}

const ChatThreadContent = ({
    stored,
    conversationId,
    viewKey,
    isAsking,
    scope,
    modeControl,
}: ChatThreadContentProps) => {
    const handleAnswered = useConversationAddress({
        routeId: conversationId,
        viewKey,
    })
    const chat = useChat({
        stored,
        collectionIds: scope.collectionIds,
        mode: modeControl.mode,
        onAnswered: handleAnswered,
    })
    const isBlocked = scope.collectionIds?.length === 0
    const isEmpty = chat.exchanges.length === 0
    const source = useSelection<Citation>()

    const handleAnswerInstead = (exchange: Exchange) => {
        modeControl.change('answer')
        chat.retryAsAnswer(exchange)
    }

    return (
        <main
            data-empty={isEmpty}
            className="flex min-w-0 flex-1 flex-col data-[empty=true]:justify-center data-[empty=true]:gap-6"
        >
            <ChatConversation
                exchanges={chat.exchanges}
                isBlocked={isBlocked}
                onRetry={chat.retry}
                onAnswerInstead={handleAnswerInstead}
                onOpenSource={source.select}
            />
            <ChatQuestionForm
                isAutoFocused={isAsking}
                isStreaming={chat.isStreaming}
                scope={scope}
                modeControl={modeControl}
                onAsk={chat.ask}
                onStop={chat.stop}
            />
            <ChatEmptyStateExampleList
                isVisible={isEmpty}
                isBlocked={isBlocked}
                mode={modeControl.mode}
                onAsk={chat.ask}
            />
            <ChatAnnouncer exchange={chat.latest} />
            <PassageDialog citation={source.selected} onClose={source.clear} />
        </main>
    )
}

export default ChatThreadContent
