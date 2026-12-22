import { Trash2 } from 'lucide-react'
import type { MouseEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { DOCUMENTS_HEADING_ID } from '@/constants/element.constant'
import type { ConversationSummary } from '@/schemas/conversation.schema'
import { DateUtility } from '@/utils/DateUtility'
import { RouteUtility } from '@/utils/RouteUtility'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type HistoryCardProps = {
    conversation: ConversationSummary
    isCurrent: boolean
    onSelect: () => void
    onDelete: (target: ConversationSummary) => void
}

const HistoryCard = ({
    conversation,
    isCurrent,
    onSelect,
    onDelete,
}: HistoryCardProps) => {
    const { t, i18n } = useTranslation()
    const rescueRef = useFocusRescue(DOCUMENTS_HEADING_ID)
    const path = RouteUtility.toConversation(conversation.id)
    const current = decideCurrent(isCurrent)
    const updated = DateUtility.formatRecent({
        iso: conversation.updatedAt,
        now: new Date(),
        language: i18n.language,
    })
    const deleteLabel = t('history.delete', { title: conversation.title })

    const handleOpen = (event: MouseEvent) => {
        // Going where we already are would start the view over.
        if (isCurrent) event.preventDefault()
        onSelect()
    }
    const handleDelete = () => onDelete(conversation)

    return (
        <li
            data-current={isCurrent}
            className="flex shrink-0 items-center gap-1 rounded-lg border border-transparent hover:bg-surface data-[current=true]:border-line data-[current=true]:bg-surface data-[current=true]:shadow-[inset_3px_0_0_var(--color-mark)]"
        >
            <Link
                to={path}
                aria-current={current}
                title={conversation.title}
                onClick={handleOpen}
                className="flex min-h-11 min-w-0 flex-1 flex-col justify-center rounded-lg px-3 py-1"
            >
                <span className="truncate text-sm font-medium">
                    {conversation.title}
                </span>
                <span className="text-xs text-muted">{updated}</span>
            </Link>
            <button
                ref={rescueRef}
                type="button"
                aria-label={deleteLabel}
                aria-haspopup="dialog"
                onClick={handleDelete}
                className="flex size-10 shrink-0 items-center justify-center rounded-md text-muted hover:bg-sunken hover:text-danger"
            >
                <Trash2 aria-hidden="true" className="size-4" />
            </button>
        </li>
    )
}

const decideCurrent = (isCurrent: boolean) => {
    if (isCurrent) return 'page'

    return 'false'
}

export default HistoryCard
