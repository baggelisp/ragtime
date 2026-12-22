import type { ConversationSummary } from '@/schemas/conversation.schema'
import HistoryCard from './HistoryCard'

type HistoryListProps = {
    conversations: ConversationSummary[]
    currentId: string | null
    onSelect: () => void
    onDelete: (target: ConversationSummary) => void
}

const HistoryList = ({
    conversations,
    currentId,
    onSelect,
    onDelete,
}: HistoryListProps) => {
    return (
        // Its own scroll keeps the documents within reach under a long history.
        <ul className="flex max-h-[min(18rem,35dvh)] flex-col gap-0.5 overflow-y-auto">
            {conversations.map((conversation) => (
                <HistoryCard
                    key={conversation.id}
                    conversation={conversation}
                    isCurrent={conversation.id === currentId}
                    onSelect={onSelect}
                    onDelete={onDelete}
                />
            ))}
        </ul>
    )
}

export default HistoryList
