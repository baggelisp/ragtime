import { AnswerUtility } from '@/utils/AnswerUtility'
import type { Exchange } from '../../_hooks/chat.reducer'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerBlockList from './ChatAnswerBlockList'

type ChatAnswerProps = { exchange: Exchange; sources: SourceControls }

const ChatAnswer = ({ exchange, sources }: ChatAnswerProps) => {
    const blocks = AnswerUtility.parse({
        text: exchange.answer,
        citedIndexes: sources.citations.map((citation) => citation.index),
    })
    const isStreaming = exchange.status === 'streaming'

    if (blocks.length === 0) return null

    return (
        <ChatAnswerBlockList
            blocks={blocks}
            isStreaming={isStreaming}
            sources={sources}
        />
    )
}

export default ChatAnswer
