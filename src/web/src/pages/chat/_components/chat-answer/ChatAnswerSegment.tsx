import type { AnswerSegment } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerCitationList from './ChatAnswerCitationList'

type ChatAnswerSegmentProps = {
    segment: AnswerSegment
    sources: SourceControls
}

const ChatAnswerSegment = ({ segment, sources }: ChatAnswerSegmentProps) => {
    if (segment.type === 'citations') {
        return (
            <ChatAnswerCitationList
                indexes={segment.indexes}
                sources={sources}
            />
        )
    }
    if (segment.isBold) {
        return <strong className="font-semibold">{segment.text}</strong>
    }

    return <span>{segment.text}</span>
}

export default ChatAnswerSegment
