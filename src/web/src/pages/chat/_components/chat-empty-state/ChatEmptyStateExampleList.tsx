import { useTranslation } from 'react-i18next'
import type { ChatMode } from '@/constants/chat.constant'
import {
    AGENT_EXAMPLE_QUESTIONS,
    EXAMPLE_QUESTIONS,
} from '@/constants/example.constant'
import ChatEmptyStateExampleCard from './ChatEmptyStateExampleCard'

type ChatEmptyStateExampleListProps = {
    isVisible: boolean
    isBlocked: boolean
    mode: ChatMode
    onAsk: (question: string) => void
}

const ChatEmptyStateExampleList = ({
    isVisible,
    isBlocked,
    mode,
    onAsk,
}: ChatEmptyStateExampleListProps) => {
    const { t } = useTranslation()
    const examples = decideExamples(mode)

    if (!isVisible) return null

    return (
        <ul
            aria-label={t('empty.examples')}
            className="grid w-full max-w-4xl grid-cols-1 gap-2 self-center px-4 pt-3 pb-8 md:grid-cols-2 md:gap-4 xl:grid-cols-4"
        >
            {examples.map((example) => (
                <ChatEmptyStateExampleCard
                    key={example.questionKey}
                    icon={example.icon}
                    topic={t(example.topicKey)}
                    question={t(example.questionKey)}
                    isBlocked={isBlocked}
                    onAsk={onAsk}
                />
            ))}
        </ul>
    )
}

const decideExamples = (mode: ChatMode) =>
    mode === 'agent' ? AGENT_EXAMPLE_QUESTIONS : EXAMPLE_QUESTIONS

export default ChatEmptyStateExampleList
