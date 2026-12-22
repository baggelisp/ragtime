import { useTranslation } from 'react-i18next'
import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../../_hooks/chat.reducer'
import ChatExchange from './ChatExchange'

type ChatExchangeListProps = {
    exchanges: Exchange[]
    onRetry: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatExchangeList = ({
    exchanges,
    onRetry,
    onOpenSource,
}: ChatExchangeListProps) => {
    const { t } = useTranslation()

    return (
        <ol
            aria-label={t('chat.conversation')}
            className="flex flex-1 flex-col gap-10 px-4 py-6 md:px-8 md:py-10"
        >
            {exchanges.map((exchange) => (
                <ChatExchange
                    key={exchange.id}
                    exchange={exchange}
                    onRetry={onRetry}
                    onOpenSource={onOpenSource}
                />
            ))}
        </ol>
    )
}

export default ChatExchangeList
