import ChatSidebarLanguageList from './ChatSidebarLanguageList'
import ChatSidebarModelBadge from './ChatSidebarModelBadge'

const ChatSidebarFooter = () => {
    return (
        <div className="flex flex-wrap items-center gap-2 border-t border-line px-4 py-3">
            <div className="min-w-0 flex-1">
                <ChatSidebarModelBadge />
            </div>
            <ChatSidebarLanguageList />
        </div>
    )
}

export default ChatSidebarFooter
