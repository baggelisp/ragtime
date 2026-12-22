import { PanelLeft } from 'lucide-react'
import type { RefObject } from 'react'
import { useTranslation } from 'react-i18next'
import { useDocuments } from '../../_hooks/useDocuments'

type ChatSidebarToggleProps = {
    buttonRef: RefObject<HTMLButtonElement | null>
    panelId: string
    isOpen: boolean
    onToggle: () => void
}

/** Opens the drawer on the phone. Wider screens always show the sidebar. */
const ChatSidebarToggle = ({
    buttonRef,
    panelId,
    isOpen,
    onToggle,
}: ChatSidebarToggleProps) => {
    const { t } = useTranslation()
    const documents = useDocuments()
    const readyCount =
        documents.data?.filter((item) => item.status === 'ready').length ?? 0

    return (
        <button
            ref={buttonRef}
            type="button"
            aria-expanded={isOpen}
            aria-controls={panelId}
            onClick={onToggle}
            className="flex min-h-10 items-center gap-2 rounded-lg border border-line bg-surface px-3 text-sm lg:hidden"
        >
            <PanelLeft aria-hidden="true" className="size-5" />
            <span className="sr-only">{t('sidebar.title')}</span>
            <span className="text-muted">
                {t('documents.readyCount', { count: readyCount })}
            </span>
        </button>
    )
}

export default ChatSidebarToggle
