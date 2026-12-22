import { RotateCcw, TriangleAlert } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { ErrorUtility } from '@/utils/ErrorUtility'
import type { Exchange } from '../../_hooks/chat.reducer'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type ChatExchangeAlertProps = {
    exchange: Exchange
    onRetry: (exchange: Exchange) => void
}

const ChatExchangeAlert = ({ exchange, onRetry }: ChatExchangeAlertProps) => {
    const { t } = useTranslation()
    const rescueRef = useFocusRescue(QUESTION_FIELD_ID)
    const message = t(ErrorUtility.decideMessageKey(exchange.errorCode))

    const handleRetry = () => onRetry(exchange)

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
            <button
                ref={rescueRef}
                type="button"
                onClick={handleRetry}
                className="flex min-h-10 items-center gap-2 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent"
            >
                <RotateCcw aria-hidden="true" className="size-4" />
                {t('chat.retry')}
            </button>
        </div>
    )
}

export default ChatExchangeAlert
