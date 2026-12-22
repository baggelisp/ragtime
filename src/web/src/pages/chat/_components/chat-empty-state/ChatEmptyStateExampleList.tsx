import { useTranslation } from 'react-i18next'
import { EXAMPLE_QUESTIONS } from '@/constants/example.constant'
import ChatEmptyStateExampleCard from './ChatEmptyStateExampleCard'

type ChatEmptyStateExampleListProps = {
    isBlocked: boolean
    onAsk: (question: string) => void
}

const ChatEmptyStateExampleList = ({
    isBlocked,
    onAsk,
}: ChatEmptyStateExampleListProps) => {
    const { t } = useTranslation()

    return (
        <ul
            aria-label={t('empty.examples')}
            className="grid max-w-3xl grid-cols-1 gap-3 md:grid-cols-2"
        >
            {EXAMPLE_QUESTIONS.map((example) => (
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

export default ChatEmptyStateExampleList
