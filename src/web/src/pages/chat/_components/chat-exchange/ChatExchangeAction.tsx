import { Plus, RotateCcw } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { ASK_STATE, NEW_CONVERSATION_PATH } from '@/constants/route.constant'
import type { TFunction } from 'i18next'
import type { Exchange } from '../../_hooks/chat.reducer'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type ChatExchangeActionProps = {
    isBlocked: boolean
    exchange: Exchange
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
}

const ChatExchangeAction = ({
    isBlocked,
    exchange,
    onRetry,
    onAnswerInstead,
}: ChatExchangeActionProps) => {
    const { t } = useTranslation()
    const rescueRef = useFocusRescue(QUESTION_FIELD_ID)
    // Asking again cannot help when the conversation is full or gone.
    const isOver =
        exchange.errorCode === ERROR_CODES.conversationFull
        || exchange.errorCode === ERROR_CODES.conversationNotFound

    const isUnsupported = exchange.errorCode === ERROR_CODES.agentNotSupported
    const label = decideLabel({ isUnsupported, t })

    const handleRetry = () => {
        if (isUnsupported) return onAnswerInstead(exchange)

        onRetry(exchange)
    }

    if (isOver) {
        return (
            <Link
                to={NEW_CONVERSATION_PATH}
                state={ASK_STATE}
                className="flex min-h-10 items-center gap-2 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent"
            >
                <Plus aria-hidden="true" className="size-4" />
                {t('history.newQuestion')}
            </Link>
        )
    }

    return (
        <button
            ref={rescueRef}
            type="button"
            disabled={isBlocked}
            onClick={handleRetry}
            className="flex min-h-10 items-center gap-2 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent disabled:opacity-60"
        >
            <RotateCcw aria-hidden="true" className="size-4" />
            {label}
        </button>
    )
}

type DecideLabelParams = { isUnsupported: boolean; t: TFunction }

const decideLabel = ({ isUnsupported, t }: DecideLabelParams) =>
    isUnsupported ? t('chat.askInAnswerMode') : t('chat.retry')

export default ChatExchangeAction
