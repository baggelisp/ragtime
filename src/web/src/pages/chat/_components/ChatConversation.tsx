import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../_hooks/chat.reducer'
import ChatEmptyState from './chat-empty-state/ChatEmptyState'
import ChatExchangeList from './chat-exchange/ChatExchangeList'

type ChatConversationProps = {
    exchanges: Exchange[]
    onAsk: (question: string) => void
    onRetry: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatConversation = ({
    exchanges,
    onAsk,
    onRetry,
    onOpenSource,
}: ChatConversationProps) => {
    if (exchanges.length === 0) return <ChatEmptyState onAsk={onAsk} />

    return (
        <ChatExchangeList
            exchanges={exchanges}
            onRetry={onRetry}
            onOpenSource={onOpenSource}
        />
    )
}

export default ChatConversation
