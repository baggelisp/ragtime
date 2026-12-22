import { TriangleAlert } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { ErrorUtility } from '@/utils/ErrorUtility'
import type { Exchange } from '../../_hooks/chat.reducer'
import ChatExchangeAction from './ChatExchangeAction'

type ChatExchangeAlertProps = {
    isBlocked: boolean
    exchange: Exchange
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
}

const ChatExchangeAlert = ({
    isBlocked,
    exchange,
    onRetry,
    onAnswerInstead,
}: ChatExchangeAlertProps) => {
    const { t } = useTranslation()
    const message = t(ErrorUtility.decideMessageKey(exchange.errorCode))

    if (exchange.status !== 'failed') return null

    return (
        <div
            role="alert"
            className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-danger/50 bg-surface p-4"
        >
            <p className="flex min-w-0 flex-1 basis-60 items-start gap-3">
                <TriangleAlert
                    aria-hidden="true"
                    className="mt-0.5 size-5 shrink-0 text-danger"
                />
                {message}
            </p>
            <ChatExchangeAction
                exchange={exchange}
                isBlocked={isBlocked}
                onRetry={onRetry}
                onAnswerInstead={onAnswerInstead}
            />
        </div>
    )
}

export default ChatExchangeAlert
