import type { ChatMode } from '@/constants/chat.constant'
import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../_hooks/chat.reducer'
import ChatEmptyState from './chat-empty-state/ChatEmptyState'
import ChatExchangeList from './chat-exchange/ChatExchangeList'

type ChatConversationProps = {
    isBlocked: boolean
    mode: ChatMode
    exchanges: Exchange[]
    onAsk: (question: string) => void
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatConversation = ({
    isBlocked,
    mode,
    exchanges,
    onAsk,
    onRetry,
    onAnswerInstead,
    onOpenSource,
}: ChatConversationProps) => {
    if (exchanges.length === 0)
        return (
            <ChatEmptyState isBlocked={isBlocked} mode={mode} onAsk={onAsk} />
        )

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
