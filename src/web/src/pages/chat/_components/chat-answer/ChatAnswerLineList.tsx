import type { AnswerLine } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerSegmentList from './ChatAnswerSegmentList'

type ChatAnswerLineListProps = {
    lines: AnswerLine[]
    sources: SourceControls
}

const ChatAnswerLineList = ({ lines, sources }: ChatAnswerLineListProps) => {
    return (
        <p>
            {lines.map((line) => (
                <ChatAnswerSegmentList
                    key={line.key}
                    segments={line.segments}
                    sources={sources}
                />
            ))}
        </p>
    )
}

export default ChatAnswerLineList
