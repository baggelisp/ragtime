import type { SourceControls } from '../../_hooks/source-controls'
import ChatSourcesCard from './ChatSourcesCard'

type ChatSourcesListProps = { sources: SourceControls }

const ChatSourcesList = ({ sources }: ChatSourcesListProps) => {
    const citations = sources.citations.toSorted(
        (first, second) => first.index - second.index,
    )

    return (
        <ul className="grid grid-cols-1 gap-2 md:grid-cols-2 xl:grid-cols-1">
            {citations.map((citation) => (
                <ChatSourcesCard
                    key={citation.index}
                    citation={citation}
                    sources={sources}
                />
            ))}
        </ul>
    )
}

export default ChatSourcesList
