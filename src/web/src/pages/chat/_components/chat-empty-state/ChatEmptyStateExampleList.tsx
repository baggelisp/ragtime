import { useTranslation } from 'react-i18next'
import { EXAMPLE_QUESTIONS } from '@/constants/example.constant'
import ChatEmptyStateExampleCard from './ChatEmptyStateExampleCard'

type ChatEmptyStateExampleListProps = { onAsk: (question: string) => void }

const ChatEmptyStateExampleList = ({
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
                    onAsk={onAsk}
                />
            ))}
        </ul>
    )
}

export default ChatEmptyStateExampleList
