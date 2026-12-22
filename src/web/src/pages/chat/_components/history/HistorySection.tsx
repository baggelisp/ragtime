import type { TFunction } from 'i18next'
import { Plus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { ASK_STATE, NEW_CONVERSATION_PATH } from '@/constants/route.constant'
import type { ConversationSummary } from '@/schemas/conversation.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import { useConversations } from '../../_hooks/useConversations'
import { useDeleteConversation } from '../../_hooks/useDeleteConversation'
import { useSelection } from '../../_hooks/useSelection'
import DeleteDialog from '../DeleteDialog'
import InlineAlert from '../InlineAlert'
import LoadAlert from '../LoadAlert'
import HistoryList from './HistoryList'

type HistorySectionProps = {
    conversationId: string | null
    onSelect: () => void
}

type DecideDeletionBodyParams = {
    target: ConversationSummary | null
    t: TFunction
}

const HEADING_ID = 'history-heading'

const HistorySection = ({ conversationId, onSelect }: HistorySectionProps) => {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const conversations = useConversations()
    const deletion = useSelection<ConversationSummary>()

    const handleDeleted = (id: string) => {
        if (id !== conversationId) return

        void navigate(NEW_CONVERSATION_PATH, { replace: true })
    }
    const removal = useDeleteConversation(handleDeleted)

    const deletionBody = decideDeletionBody({ target: deletion.selected, t })
    const deleteMessage = decideDeleteMessage(removal.error, t)
    const handleRetry = () => void conversations.refetch()
    const handleConfirmDelete = () => {
        if (deletion.selected) removal.mutate(deletion.selected.id)
    }

    if (!conversations.data) {
        return <LoadAlert error={conversations.error} onRetry={handleRetry} />
    }
    if (conversations.data.length === 0) return null

    return (
        <nav aria-labelledby={HEADING_ID} className="flex flex-col gap-3">
            <div className="flex items-center justify-between gap-2">
                <h2
                    id={HEADING_ID}
                    className="text-xs font-semibold tracking-widest text-muted uppercase"
                >
                    {t('history.title')}
                </h2>
                <Link
                    to={NEW_CONVERSATION_PATH}
                    state={ASK_STATE}
                    onClick={onSelect}
                    className="flex min-h-10 items-center gap-1.5 rounded-full border border-accent px-3 text-sm font-semibold hover:bg-surface"
                >
                    <Plus aria-hidden="true" className="size-4" />
                    {t('history.newQuestion')}
                </Link>
            </div>
            <InlineAlert message={deleteMessage} />
            <HistoryList
                conversations={conversations.data}
                currentId={conversationId}
                onSelect={onSelect}
                onDelete={deletion.select}
            />
            <DeleteDialog
                title={t('history.deleteTitle')}
                body={deletionBody}
                onClose={deletion.clear}
                onConfirm={handleConfirmDelete}
            />
        </nav>
    )
}

const decideDeletionBody = ({ target, t }: DecideDeletionBodyParams) => {
    if (!target) return null

    return t('history.deleteBody', { title: target.title })
}

const decideDeleteMessage = (error: Error | null, t: TFunction) => {
    if (!error) return null

    return t(ErrorUtility.decideMessageKey(HttpUtility.decideErrorCode(error)))
}

export default HistorySection
