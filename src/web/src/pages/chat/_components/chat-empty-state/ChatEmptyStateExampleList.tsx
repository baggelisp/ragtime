import { useTranslation } from 'react-i18next'
import type { ChatMode } from '@/constants/chat.constant'
import {
    AGENT_EXAMPLE_QUESTIONS,
    EXAMPLE_QUESTIONS,
} from '@/constants/example.constant'
import ChatEmptyStateExampleCard from './ChatEmptyStateExampleCard'

type ChatEmptyStateExampleListProps = {
    isBlocked: boolean
    mode: ChatMode
    onAsk: (question: string) => void
}

const ChatEmptyStateExampleList = ({
    isBlocked,
    mode,
    onAsk,
}: ChatEmptyStateExampleListProps) => {
    const { t } = useTranslation()
    const examples = decideExamples(mode)

    return (
        <ul
            aria-label={t('empty.examples')}
            className="grid max-w-3xl grid-cols-1 gap-3 md:grid-cols-2"
        >
            {examples.map((example) => (
                <ChatEmptyStateExampleCard
                    key={example.questionKey}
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
