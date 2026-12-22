import type { AnswerBlock } from '@/utils/AnswerUtility'
import type { SourceControls } from '../../_hooks/source-controls'
import ChatAnswerItem from './ChatAnswerItem'

type ChatAnswerListProps = {
    list: Extract<AnswerBlock, { type: 'list' }>
    sources: SourceControls
}

const ChatAnswerList = ({ list, sources }: ChatAnswerListProps) => {
    if (list.isOrdered) {
        return (
            <ol
                start={list.start}
                className="flex list-decimal flex-col gap-2 pl-6 marker:font-serif marker:font-bold marker:text-accent"
            >
                {list.items.map((item) => (
                    <ChatAnswerItem
                        key={item.key}
                        item={item}
                        sources={sources}
                    />
                ))}
            </ol>
        )
    }

    return (
        <ul className="flex list-disc flex-col gap-2 pl-6 marker:text-accent">
            {list.items.map((item) => (
                <ChatAnswerItem key={item.key} item={item} sources={sources} />
            ))}
        </ul>
    )
}

export default ChatAnswerList
