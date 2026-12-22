import { useTranslation } from 'react-i18next'
import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../../_hooks/chat.reducer'
import ChatExchange from './ChatExchange'

type ChatExchangeListProps = {
    isBlocked: boolean
    exchanges: Exchange[]
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatExchangeList = ({
    isBlocked,
    exchanges,
    onRetry,
    onAnswerInstead,
    onOpenSource,
}: ChatExchangeListProps) => {
    const { t } = useTranslation()

    return (
        <ol
            aria-label={t('chat.conversation')}
            className="flex w-full max-w-3xl flex-1 flex-col gap-10 self-center px-4 py-6"
        >
            {exchanges.map((exchange) => (
                <ChatExchange
                    key={exchange.id}
                    exchange={exchange}
                    isBlocked={isBlocked}
                    onRetry={onRetry}
                    onAnswerInstead={onAnswerInstead}
                    onOpenSource={onOpenSource}
                />
            ))}
        </ol>
    )
}

export default ChatExchangeList
