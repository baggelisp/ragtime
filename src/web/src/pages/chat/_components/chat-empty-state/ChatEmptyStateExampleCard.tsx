import { ArrowUpRight } from 'lucide-react'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type ChatEmptyStateExampleCardProps = {
    isBlocked: boolean
    topic: string
    question: string
    onAsk: (question: string) => void
}

const ChatEmptyStateExampleCard = ({
    isBlocked,
    topic,
    question,
    onAsk,
}: ChatEmptyStateExampleCardProps) => {
    const rescueRef = useFocusRescue(QUESTION_FIELD_ID)
    const handleClick = () => onAsk(question)

    return (
        <li className="flex">
            <button
                ref={rescueRef}
                type="button"
                disabled={isBlocked}
                onClick={handleClick}
                className="group flex w-full flex-col gap-1 rounded-xl border border-line bg-surface p-3 text-left md:gap-2 md:p-4 shadow-sm transition enabled:hover:border-accent enabled:hover:shadow-md disabled:opacity-60 motion-safe:enabled:hover:-translate-y-0.5"
            >
                <span className="flex items-center justify-between gap-2 text-xs font-semibold tracking-wider text-muted uppercase">
                    {topic}
                    <span className="flex size-7 shrink-0 items-center justify-center rounded-full border border-line transition group-hover:border-mark group-hover:bg-mark group-hover:text-on-mark">
                        <ArrowUpRight aria-hidden="true" className="size-4" />
                    </span>
                </span>
                <span className="font-serif text-base leading-snug md:text-lg text-pretty">
                    {question}
                </span>
            </button>
        </li>
    )
}

export default ChatEmptyStateExampleCard
