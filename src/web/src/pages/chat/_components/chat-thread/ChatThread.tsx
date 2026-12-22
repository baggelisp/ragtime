import { useState } from 'react'
import type { SearchScope } from '../../_hooks/search-scope'
import { useConversation } from '../../_hooks/useConversation'
import ChatThreadContent from './ChatThreadContent'
import ChatThreadStatus from './ChatThreadStatus'

type ChatThreadProps = {
    conversationId: string | null
    viewKey: string
    isAsking: boolean
    scope: SearchScope
}

const ChatThread = ({
    conversationId,
    viewKey,
    isAsking,
    scope,
}: ChatThreadProps) => {
    // Only a view opened on a conversation loads it. A new one already shows its answer
    // when its address changes.
    const [openedId] = useState(conversationId)
    const conversation = useConversation(openedId, viewKey)
    const stored = conversation.data ?? null

    if (openedId && !stored) {
        return <ChatThreadStatus conversation={conversation} />
    }

    return (
        <ChatThreadContent
            stored={stored}
            conversationId={conversationId}
            viewKey={viewKey}
            isAsking={isAsking}
            scope={scope}
        />
    )
}

export default ChatThread
