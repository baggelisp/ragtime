import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../_hooks/chat.reducer'
import ChatEmptyState from './chat-empty-state/ChatEmptyState'
import ChatExchangeList from './chat-exchange/ChatExchangeList'

type ChatConversationProps = {
    isBlocked: boolean
    exchanges: Exchange[]
    onAsk: (question: string) => void
    onRetry: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatConversation = ({
    isBlocked,
    exchanges,
    onAsk,
    onRetry,
    onOpenSource,
}: ChatConversationProps) => {
    if (exchanges.length === 0)
        return <ChatEmptyState isBlocked={isBlocked} onAsk={onAsk} />

    return (
        <ChatExchangeList
            exchanges={exchanges}
            isBlocked={isBlocked}
            onRetry={onRetry}
            onOpenSource={onOpenSource}
        />
    )
}

export default ChatConversation
