import type { AnswerLine } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerSegmentList from './ChatAnswerSegmentList'

type ChatAnswerItemProps = { item: AnswerLine; sources: SourceControls }

const ChatAnswerItem = ({ item, sources }: ChatAnswerItemProps) => {
    return (
        <li>
            <ChatAnswerSegmentList segments={item.segments} sources={sources} />
        </li>
    )
}

export default ChatAnswerItem
