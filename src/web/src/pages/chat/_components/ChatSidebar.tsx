import { ChevronDown, Library } from 'lucide-react'
import { useRef } from 'react'
import { useTranslation } from 'react-i18next'
import type { CollectionSelection } from '../_hooks/useCollectionSelection'
import { useDocuments } from '../_hooks/useDocuments'
import { useToggle } from '../_hooks/useToggle'
import DocumentsSection from './documents/DocumentsSection'
import HistorySection from './history/HistorySection'

type ChatSidebarProps = {
    conversationId: string | null
    selection: CollectionSelection
}

const PANEL_ID = 'sidebar-panel'

const ChatSidebar = ({ conversationId, selection }: ChatSidebarProps) => {
    const { t } = useTranslation()
    const documents = useDocuments()
    const panel = useToggle()
    const toggleRef = useRef<HTMLButtonElement>(null)

    const readyCount =
        documents.data?.filter((item) => item.status === 'ready').length ?? 0

    // On the phone the chosen link hides with the drawer, so focus goes to its button.
    const handleSelect = () => {
        if (!panel.isOn) return

        panel.close()
        toggleRef.current?.focus()
    }

    return (
        <aside className="border-b border-line bg-sunken lg:border-r lg:border-b-0">
            <div className="flex flex-col lg:sticky lg:top-0 lg:max-h-dvh lg:overflow-y-auto">
                <button
                    ref={toggleRef}
                    type="button"
                    aria-expanded={panel.isOn}
                    aria-controls={PANEL_ID}
                    onClick={panel.toggle}
                    className="group flex min-h-12 items-center gap-3 px-4 text-left font-semibold lg:hidden"
                >
                    <Library aria-hidden="true" className="size-5" />
                    <span className="flex-1">{t('sidebar.title')}</span>
                    <span className="text-sm font-normal text-muted">
                        {t('documents.readyCount', { count: readyCount })}
                    </span>
                    <ChevronDown
                        aria-hidden="true"
                        className="size-5 transition group-aria-expanded:rotate-180"
                    />
                </button>
                <div
                    id={PANEL_ID}
                    data-open={panel.isOn}
                    className="hidden flex-col gap-6 p-4 data-[open=true]:flex lg:flex lg:p-5"
                >
                    <HistorySection
                        conversationId={conversationId}
                        onSelect={handleSelect}
                    />
                    <DocumentsSection selection={selection} />
                </div>
            </div>
        </aside>
    )
}

export default ChatSidebar
