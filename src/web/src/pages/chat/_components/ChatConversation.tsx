import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../_hooks/chat.reducer'
import ChatEmptyState from './chat-empty-state/ChatEmptyState'
import ChatExchangeList from './chat-exchange/ChatExchangeList'

type ChatConversationProps = {
    isBlocked: boolean
    exchanges: Exchange[]
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatConversation = ({
    isBlocked,
    exchanges,
    onRetry,
    onAnswerInstead,
    onOpenSource,
}: ChatConversationProps) => {
    if (exchanges.length === 0) return <ChatEmptyState />

    return (
        <ChatExchangeList
            exchanges={exchanges}
            isBlocked={isBlocked}
            onRetry={onRetry}
            onAnswerInstead={onAnswerInstead}
            onOpenSource={onOpenSource}
        />
    )
}

export default ChatConversation
