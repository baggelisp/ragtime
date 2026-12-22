import { CirclePlus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ASK_STATE, NEW_CONVERSATION_PATH } from '@/constants/route.constant'

type ChatSidebarNewLinkProps = { onSelect: () => void }

const ChatSidebarNewLink = ({ onSelect }: ChatSidebarNewLinkProps) => {
    const { t } = useTranslation()

    return (
        <Link
            to={NEW_CONVERSATION_PATH}
            state={ASK_STATE}
            onClick={onSelect}
            className="flex min-h-10 shrink-0 items-center gap-2.5 rounded-lg px-2 text-sm font-medium hover:bg-soft"
        >
            <CirclePlus aria-hidden="true" className="size-5" />
            {t('history.newQuestion')}
        </Link>
    )
}

export default ChatSidebarNewLink
