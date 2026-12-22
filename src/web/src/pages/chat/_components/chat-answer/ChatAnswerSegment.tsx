import type { AnswerSegment } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerCitation from './ChatAnswerCitation'

type ChatAnswerSegmentProps = {
    segment: AnswerSegment
    sources: SourceControls
}

const ChatAnswerSegment = ({ segment, sources }: ChatAnswerSegmentProps) => {
    if (segment.type === 'citation') {
        const citation = sources.citations.find(
            (candidate) => candidate.index === segment.index,
        )

        return (
            <ChatAnswerCitation citation={citation ?? null} sources={sources} />
        )
    }
    if (segment.isBold) {
        return <strong className="font-semibold">{segment.text}</strong>
    }

    return <span>{segment.text}</span>
}

export default ChatAnswerSegment
