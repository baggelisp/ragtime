import type { AnswerBlock } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerLineList from './ChatAnswerLineList'
import ChatAnswerList from './ChatAnswerList'

type ChatAnswerBlockProps = { block: AnswerBlock; sources: SourceControls }

const ChatAnswerBlock = ({ block, sources }: ChatAnswerBlockProps) => {
    if (block.type === 'list') {
        return <ChatAnswerList list={block} sources={sources} />
    }

    return <ChatAnswerLineList lines={block.lines} sources={sources} />
}

export default ChatAnswerBlock
