import { useTranslation } from 'react-i18next'
import { useLocation, useMatch } from 'react-router'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { CONVERSATION_PATH } from '@/constants/route.constant'
import { routeStateSchema } from '@/schemas/route.schema'
import { CollectionUtility } from '@/utils/CollectionUtility'
import ChatHeader from './_components/chat-header/ChatHeader'
import ChatThread from './_components/chat-thread/ChatThread'
import ChatSidebar from './_components/ChatSidebar'
import { useChatMode } from './_hooks/useChatMode'
import { useCollections } from './_hooks/useCollections'
import { useCollectionSelection } from './_hooks/useCollectionSelection'

const ChatPage = () => {
    const { t } = useTranslation()
    const location = useLocation()
    const match = useMatch(CONVERSATION_PATH)
    const conversationId = match?.params.conversationId ?? null
    const state = routeStateSchema.parse(location.state)
    // Each history entry is its own view, except the one that names a new conversation.
    const viewKey = state.viewKey ?? location.key
    const isAsking = state.isAsking ?? false
    const collections = useCollections()
    const selection = useCollectionSelection()
    const modeControl = useChatMode()
    const scope = {
        collectionIds: CollectionUtility.decideSearchedIds({
            collections: collections.data ?? null,
            excludedIds: selection.excludedIds,
        }),
        total: collections.data?.length ?? 0,
    }

    return (
        <div className="flex min-h-dvh flex-col">
            <a
                href={`#${QUESTION_FIELD_ID}`}
                className="sr-only z-30 rounded-md bg-mark px-4 py-3 font-medium text-on-mark focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
            >
                {t('app.skipToChat')}
            </a>
            <ChatHeader />
            <div className="flex flex-1 flex-col lg:grid lg:grid-cols-[19rem_minmax(0,1fr)]">
                <ChatSidebar
                    conversationId={conversationId}
                    selection={selection}
                />
                <ChatThread
                    key={viewKey}
                    conversationId={conversationId}
                    viewKey={viewKey}
                    isAsking={isAsking}
                    scope={scope}
                    modeControl={modeControl}
                />
            </div>
        </div>
    )
}

export default ChatPage
