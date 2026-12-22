import type { Citation } from '@/schemas/chat.schema'
import type { Exchange } from '../../_hooks/chat.reducer'
import { useActiveSource } from '../../_hooks/useActiveSource'
import { useScrollIntoView } from '../../_hooks/useScrollIntoView'
import ChatAnswer from '../chat-answer/ChatAnswer'
import ChatSources from '../chat-sources/ChatSources'
import ChatSteps from '../chat-steps/ChatSteps'
import ChatExchangeAlert from './ChatExchangeAlert'
import ChatExchangeStatus from './ChatExchangeStatus'

type ChatExchangeProps = {
    isBlocked: boolean
    exchange: Exchange
    onRetry: (exchange: Exchange) => void
    onAnswerInstead: (exchange: Exchange) => void
    onOpenSource: (citation: Citation) => void
}

const ChatExchange = ({
    isBlocked,
    exchange,
    onRetry,
    onAnswerInstead,
    onOpenSource,
}: ChatExchangeProps) => {
    const scrollRef = useScrollIntoView()
    const active = useActiveSource()
    const sources = {
        citations: exchange.citations,
        activeIndex: active.index,
        activate: active.activate,
        open: onOpenSource,
    }

    // The latest follow-up fills the screen: its question can move to the top and its answer grows in view.
    return (
        <li
            ref={scrollRef}
            className="flex scroll-mt-4 flex-col gap-6 not-first:last:min-h-[calc(100dvh-11rem)] motion-safe:animate-rise"
        >
            <h2 className="max-w-[85%] self-end rounded-xl bg-soft px-4 py-2.5 text-base leading-relaxed whitespace-pre-line">
                {exchange.question}
            </h2>
            <div className="flex min-w-0 flex-col gap-6">
                <div className="flex min-w-0 flex-col gap-4">
                    <ChatSteps exchange={exchange} />
                    <ChatAnswer exchange={exchange} sources={sources} />
                    <ChatExchangeStatus exchange={exchange} />
                    <ChatExchangeAlert
                        exchange={exchange}
                        isBlocked={isBlocked}
                        onRetry={onRetry}
                        onAnswerInstead={onAnswerInstead}
                    />
                </div>
                <ChatSources exchange={exchange} sources={sources} />
            </div>
        </li>
    )
}

export default ChatExchange
