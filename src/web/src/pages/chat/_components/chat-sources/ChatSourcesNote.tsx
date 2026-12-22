import { useTranslation } from 'react-i18next'

type ChatSourcesNoteProps = { isVisible: boolean }

const ChatSourcesNote = ({ isVisible }: ChatSourcesNoteProps) => {
    const { t } = useTranslation()

    if (!isVisible) return null

    return (
        <p className="border-t border-line pt-4 text-sm text-muted xl:border-t-0 xl:border-l-2 xl:pt-0 xl:pl-4">
            {t('sources.none')}
        </p>
    )
}

export default ChatSourcesNote
