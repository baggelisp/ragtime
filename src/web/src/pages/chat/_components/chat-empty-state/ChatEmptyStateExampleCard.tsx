import type { LucideIcon } from 'lucide-react'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type ChatEmptyStateExampleCardProps = {
    isBlocked: boolean
    icon: LucideIcon
    topic: string
    question: string
    onAsk: (question: string) => void
}

const ChatEmptyStateExampleCard = ({
    isBlocked,
    icon: Icon,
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
                className="flex w-full items-start gap-3 rounded-xl border border-line bg-surface p-3 text-left transition enabled:hover:bg-soft disabled:opacity-60 md:flex-col md:gap-4 md:p-4"
            >
                <Icon aria-hidden="true" className="size-5 shrink-0" />
                <span className="flex min-w-0 flex-col gap-1">
                    <span className="text-sm font-medium">{topic}</span>
                    <span className="text-sm leading-normal text-pretty text-muted">
                        {question}
                    </span>
                </span>
            </button>
        </li>
    )
}

export default ChatEmptyStateExampleCard
