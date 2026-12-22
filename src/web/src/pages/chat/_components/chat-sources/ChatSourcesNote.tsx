import { useTranslation } from 'react-i18next'

type ChatSourcesNoteProps = { isVisible: boolean }

const ChatSourcesNote = ({ isVisible }: ChatSourcesNoteProps) => {
    const { t } = useTranslation()

    if (!isVisible) return null

    return <p className="text-sm text-muted">{t('sources.none')}</p>
}

export default ChatSourcesNote
