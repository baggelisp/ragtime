import { useRef } from 'react'
import type { CollectionSelection } from '../../_hooks/useCollectionSelection'
import { useToggle } from '../../_hooks/useToggle'
import DocumentsSection from '../documents/DocumentsSection'
import HistorySection from '../history/HistorySection'
import ChatSidebarFooter from './ChatSidebarFooter'
import ChatSidebarLogo from './ChatSidebarLogo'
import ChatSidebarNewLink from './ChatSidebarNewLink'
import ChatSidebarToggle from './ChatSidebarToggle'

type ChatSidebarProps = {
    conversationId: string | null
    selection: CollectionSelection
}

const PANEL_ID = 'sidebar-panel'

const ChatSidebar = ({ conversationId, selection }: ChatSidebarProps) => {
    const panel = useToggle()
    const toggleRef = useRef<HTMLButtonElement>(null)

    // On the phone the chosen link hides with the drawer, so focus goes to its button.
    const handleSelect = () => {
        if (!panel.isOn) return

        panel.close()
        toggleRef.current?.focus()
    }

    return (
        <aside className="border-b border-line bg-sunken lg:border-r lg:border-b-0">
            <div className="flex flex-col lg:sticky lg:top-0 lg:h-dvh">
                <div className="flex min-h-14 items-center justify-between gap-3 px-4">
                    <ChatSidebarLogo />
                    <ChatSidebarToggle
                        buttonRef={toggleRef}
                        panelId={PANEL_ID}
                        isOpen={panel.isOn}
                        onToggle={panel.toggle}
                    />
                </div>
                <div
                    id={PANEL_ID}
                    data-open={panel.isOn}
                    className="hidden min-h-0 flex-1 flex-col data-[open=true]:flex lg:flex"
                >
                    <div className="flex min-h-0 flex-1 flex-col gap-6 overflow-y-auto px-2 pt-1 pb-6">
                        <ChatSidebarNewLink onSelect={handleSelect} />
                        <HistorySection
                            conversationId={conversationId}
                            onSelect={handleSelect}
                        />
                        <DocumentsSection selection={selection} />
                    </div>
                    <ChatSidebarFooter />
                </div>
            </div>
        </aside>
    )
}

export default ChatSidebar
