import { ChevronRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { Exchange } from '../../_hooks/chat.reducer'
import ChatStepsList from './ChatStepsList'

type ChatStepsProps = { exchange: Exchange }

/** Open while the agent works, folded away once the answer is complete. */
const ChatSteps = ({ exchange }: ChatStepsProps) => {
    const { t } = useTranslation()
    const count = exchange.steps.length
    const isRunning = exchange.status === 'streaming'

    if (count === 0) return null

    if (isRunning) {
        return <ChatStepsList steps={exchange.steps} isRunning={isRunning} />
    }

    return (
        <details className="group text-sm text-muted">
            <summary className="flex min-h-10 w-fit list-none items-center gap-1.5 rounded-md pr-2 font-medium hover:text-ink [&::-webkit-details-marker]:hidden">
                <ChevronRight
                    aria-hidden="true"
                    className="size-4 group-open:rotate-90 motion-safe:transition-transform"
                />
                {t('steps.count', { count })}
            </summary>
            <ChatStepsList steps={exchange.steps} isRunning={isRunning} />
        </details>
    )
}

export default ChatSteps
