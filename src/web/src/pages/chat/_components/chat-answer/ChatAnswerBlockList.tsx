import type { AnswerBlock } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerBlock from './ChatAnswerBlock'

type ChatAnswerBlockListProps = {
    blocks: AnswerBlock[]
    isStreaming: boolean
    sources: SourceControls
}

const ChatAnswerBlockList = ({
    blocks,
    isStreaming,
    sources,
}: ChatAnswerBlockListProps) => {
    return (
        // While streaming, an amber caret follows the last block.
        <div
            aria-busy={isStreaming}
            className="answer-caret flex flex-col gap-4 text-lg leading-8"
        >
            {blocks.map((block) => (
                <ChatAnswerBlock
                    key={block.key}
                    block={block}
                    sources={sources}
                />
            ))}
        </div>
    )
}

export default ChatAnswerBlockList
