import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { Exchange } from '../../_hooks/chat.reducer'

type ChatExchangeStatusProps = { exchange: Exchange }

type DecideTextParams = { exchange: Exchange; t: TFunction }

const ChatExchangeStatus = ({ exchange }: ChatExchangeStatusProps) => {
    const { t } = useTranslation()
    const text = decideText({ exchange, t })
    const isWaiting = exchange.status === 'streaming'

    if (!text) return null

    return (
        <p className="flex items-center gap-3 text-sm text-muted">
            <span
                aria-hidden="true"
                data-visible={isWaiting}
                className="hidden size-2.5 rounded-full bg-accent data-[visible=true]:block motion-safe:animate-ping"
            />
            {text}
        </p>
    )
}

const decideText = ({ exchange, t }: DecideTextParams) => {
    if (exchange.status === 'stopped') return t('chat.stopped')
    if (exchange.status !== 'streaming' || exchange.answer) return null
    // A running step already says what is going on.
    if (exchange.steps.some((step) => step.status === 'started')) return null
    if (exchange.steps.length > 0) return t('chat.working')

    return t('chat.thinking')
}

export default ChatExchangeStatus
