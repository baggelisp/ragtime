import type { AnswerSegment } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerSegment from './ChatAnswerSegment'

type ChatAnswerSegmentListProps = {
    segments: AnswerSegment[]
    sources: SourceControls
}

const ChatAnswerSegmentList = ({
    segments,
    sources,
}: ChatAnswerSegmentListProps) => {
    return (
        <span className="block">
            {segments.map((segment) => (
                <ChatAnswerSegment
                    key={segment.key}
                    segment={segment}
                    sources={sources}
                />
            ))}
        </span>
    )
}

export default ChatAnswerSegmentList
