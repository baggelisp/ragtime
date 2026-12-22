import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerCitation from './ChatAnswerCitation'

type ChatAnswerCitationListProps = {
    indexes: number[]
    sources: SourceControls
}

const ChatAnswerCitationList = ({
    indexes,
    sources,
}: ChatAnswerCitationListProps) => {
    const citations = indexes.flatMap((index) =>
        sources.citations.filter((citation) => citation.index === index),
    )

    return (
        // Touch needs 20px between chips, so that their 40px tap targets only meet.
        <span className="inline-flex gap-5 px-0.5 pointer-fine:gap-1">
            {citations.map((citation, position) => (
                <ChatAnswerCitation
                    key={`${position}-${citation.index}`}
                    citation={citation}
                    sources={sources}
                />
            ))}
        </span>
    )
}

export default ChatAnswerCitationList
